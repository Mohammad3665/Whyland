using System.Buffers;

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

using SkiaSharp;

using Whyland.Application.Common.Abstractions.Storage;
using Whyland.Domain.Common.Errors;

namespace Whyland.Infrastructure.Storage;

/// <summary>Stores images on local disk: validation, optimization, optional WebP conversion and thumbnail generation.</summary>
public sealed class LocalImageStorageService : IImageStorageService, IDisposable
{
    #region Fields
    private const int BufferSize = 81920;
    private const int PngMaxColors = 256;

    private readonly LocalImageStorageOptions _options;
    private readonly IHostEnvironment _environment;
    private readonly ImageUploadValidator _imageUploadValidator;
    private readonly ILogger<LocalImageStorageService> _logger;
    private readonly SemaphoreSlim _processingGate;
    #endregion

    #region Construction
    /// <summary>Creates the service with the configured storage root and its collaborators.</summary>
    /// <param name="options">The storage settings.</param>
    /// <param name="environment">Resolves the content root the files are stored under.</param>
    /// <param name="imageUploadValidator">Validates the uploaded bytes before they are stored.</param>
    /// <param name="logger">Records rejected uploads and storage failures.</param>
    public LocalImageStorageService(
        IOptions<LocalImageStorageOptions> options,
        IHostEnvironment environment,
        ImageUploadValidator imageUploadValidator,
        ILogger<LocalImageStorageService> logger)
    {
        _options = options.Value;
        _environment = environment;
        _imageUploadValidator = imageUploadValidator;
        _logger = logger;
        _processingGate = new SemaphoreSlim(_options.MaxConcurrentOperations, _options.MaxConcurrentOperations);
    }
    #endregion

    /// <inheritdoc />
    public async Task<Result<StoredImage>> SaveAsync(
        Stream content,
        string fileName,
        string? contentType,
        long contentLength,
        string areaKey,
        ImageStorageSaveOptions options,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentNullException.ThrowIfNull(options);

        try
        {
            return await SaveCoreAsync(content, fileName, contentType, contentLength, areaKey, options, ct);
        }
        catch (ImageStorageFileTooLargeException ex)
        {
            _logger.LogInformation(
                "Rejected an image upload for {Area}: {SizeBytes} bytes exceeds the {MaxBytes} byte limit.",
                areaKey,
                contentLength,
                ex.MaxBytes);

            return SystemErrors.ImageTooLarge();
        }
        catch (InvalidDataException ex)
        {
            // The reason stays in the log; the caller only receives the stable code.
            _logger.LogInformation(ex, "Rejected an invalid image upload for {Area}.", areaKey);

            return SystemErrors.InvalidImage();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or NotSupportedException)
        {
            _logger.LogError(ex, "Storing an image for {Area} failed.", areaKey);

            return SystemErrors.ImageStorageFailed();
        }
    }

    /// <inheritdoc />
    public Task<Result> DeleteAsync(string areaKey, string fileName, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        try
        {
            ValidateStoredFileName(fileName);

            var paths = GetPaths(areaKey);
            File.Delete(Path.Combine(paths.OriginalDirectoryPath, fileName));
            File.Delete(Path.Combine(paths.ThumbnailDirectoryPath, fileName));

            return Task.FromResult(Result.Success());
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            _logger.LogWarning(ex, "Deleting image {FileName} from {Area} failed.", fileName, areaKey);

            return Task.FromResult(Result.Failure(SystemErrors.ImageStorageFailed()));
        }
    }

    #region Helpers
    /// <summary>Validates the upload, writes the processed image and its optional thumbnail, and moves both into place only after every step succeeded.</summary>
    /// <param name="content">The stream to read.</param>
    /// <param name="fileName">The file name.</param>
    /// <param name="contentType">The content type.</param>
    /// <param name="contentLength">The content length.</param>
    /// <param name="areaKey">The area key.</param>
    /// <param name="options">The options controlling the save.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <exception cref="ImageStorageFileTooLargeException">Thrown when the uploaded image exceeds the allowed size.</exception>
    /// <exception cref="InvalidDataException">Thrown when the stored or uploaded data is not valid.</exception>
    /// <returns>A successful result holding the stored image, or the reason the operation failed.</returns>
    private async Task<Result<StoredImage>> SaveCoreAsync(
        Stream content,
        string fileName,
        string? contentType,
        long contentLength,
        string areaKey,
        ImageStorageSaveOptions options,
        CancellationToken cancellationToken)
    {
        // Check the declared size before touching the disk, so a huge file is refused early.
        if (contentLength <= 0)
            throw new InvalidDataException("The uploaded file size is invalid.");

        if (contentLength > _options.MaxFileSizeBytes)
            throw new ImageStorageFileTooLargeException(_options.MaxFileSizeBytes);

        var paths = GetPaths(areaKey);
        await _processingGate.WaitAsync(cancellationToken);

        var operationId = Guid.NewGuid().ToString("N");
        string? inputTempPath = null;
        string? tempOriginalPath = null;
        string? tempThumbnailPath = null;
        string? finalOriginalPath = null;
        string? finalThumbnailPath = null;
        SKBitmap? downscaled = null;

        try
        {
            Directory.CreateDirectory(paths.OriginalDirectoryPath);

            if (options.GenerateThumbnail)
                Directory.CreateDirectory(paths.ThumbnailDirectoryPath);

            inputTempPath = Path.Combine(paths.OriginalDirectoryPath, $".{operationId}.upload.tmp");
            tempOriginalPath = Path.Combine(paths.OriginalDirectoryPath, $".{operationId}.original.tmp");

            await CopyToBoundedFileAsync(content, inputTempPath, contentLength, cancellationToken);

            using var validatedImage = await _imageUploadValidator.ValidateAndLoadAsync(
                inputTempPath,
                fileName,
                contentType,
                cancellationToken);

            var image = validatedImage.Image;
            var sourceRequiresResize =
                Math.Max(validatedImage.SourceWidth, validatedImage.SourceHeight) > _options.MaxOriginalDimension;

            // The decoder normally returns the image already scaled to the ceiling. When the codec
            // could not scale, this is where the longer edge is brought under it.
            if (Math.Max(image.Width, image.Height) > _options.MaxOriginalDimension)
            {
                downscaled = SkiaImageEncoder.ResizeDown(image, _options.MaxOriginalDimension);
                image = downscaled;
            }

            var originalWidth = image.Width;
            var originalHeight = image.Height;
            var outputFormat = options.ConvertToWebP ? ImageFileFormat.WebP : validatedImage.Format;
            var storedFileName = $"{operationId}{GetExtension(outputFormat)}";

            finalOriginalPath = Path.Combine(paths.OriginalDirectoryPath, storedFileName);

            // Without processing or resizing, and already under the output ceiling, the uploaded file
            // is kept as-is instead of paying for an unnecessary re-encode.
            if (options is { OptimizeImage: false, ConvertToWebP: false } &&
                !sourceRequiresResize &&
                contentLength < _options.MaxOutputImageSizeBytes)
            {
                await CopyFileAsync(inputTempPath, tempOriginalPath, cancellationToken);
            }
            else
            {
                // The ceiling applies to every format; quality and then dimensions are reduced as needed.
                var outputDimensions = SaveImageWithinSizeLimit(
                    image,
                    tempOriginalPath,
                    outputFormat,
                    _options.MaxOutputImageSizeBytes,
                    options.OptimizeImage,
                    cancellationToken);

                originalWidth = outputDimensions.Width;
                originalHeight = outputDimensions.Height;
            }

            if (options.GenerateThumbnail)
            {
                tempThumbnailPath = Path.Combine(paths.ThumbnailDirectoryPath, $".{operationId}.thumbnail.tmp");
                finalThumbnailPath = Path.Combine(paths.ThumbnailDirectoryPath, storedFileName);

                // The thumbnail is a separate bitmap, so shrinking it never affects the stored original.
                using var thumbnailImage = SkiaImageEncoder.ResizeDown(image, _options.ThumbnailMaxDimension);

                SaveImageWithinSizeLimit(
                    thumbnailImage,
                    tempThumbnailPath,
                    outputFormat,
                    _options.MaxThumbnailSizeBytes,
                    optimize: true,
                    cancellationToken);
            }

            File.Move(tempOriginalPath, finalOriginalPath);

            if (tempThumbnailPath is not null && finalThumbnailPath is not null)
                File.Move(tempThumbnailPath, finalThumbnailPath);

            return new StoredImage(
                storedFileName,
                BuildRelativePath(paths.AreaDirectoryName, _options.OriginalDirectory, storedFileName),
                options.GenerateThumbnail
                    ? BuildRelativePath(paths.AreaDirectoryName, _options.ThumbnailDirectory, storedFileName)
                    : null,
                originalWidth,
                originalHeight,
                new FileInfo(finalOriginalPath).Length);
        }
        catch
        {
            Cleanup(tempOriginalPath, tempThumbnailPath, finalOriginalPath, finalThumbnailPath);
            throw;
        }
        finally
        {
            downscaled?.Dispose();
            TryDelete(inputTempPath);
            _processingGate.Release();
        }
    }

    /// <summary>Copies the upload to a bounded temporary file. The real byte count is enforced, not just the declared Content-Length, so a lying request cannot fill the disk.</summary>
    /// <param name="source">The stream to read.</param>
    /// <param name="destinationPath">The destination path.</param>
    /// <param name="expectedLength">The expected length.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <exception cref="ImageStorageFileTooLargeException">Thrown when the uploaded image exceeds the allowed size.</exception>
    /// <exception cref="InvalidDataException">Thrown when the stored or uploaded data is not valid.</exception>
    private async Task CopyToBoundedFileAsync(
        Stream source,
        string destinationPath,
        long expectedLength,
        CancellationToken cancellationToken)
    {
        var buffer = ArrayPool<byte>.Shared.Rent(BufferSize);
        long totalBytes = 0;

        try
        {
            await using var destination = new FileStream(
                destinationPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                BufferSize,
                FileOptions.Asynchronous | FileOptions.SequentialScan);

            while (true)
            {
                var bytesRead = await source.ReadAsync(buffer.AsMemory(0, BufferSize), cancellationToken);
                if (bytesRead == 0)
                    break;

                totalBytes += bytesRead;

                if (totalBytes > _options.MaxFileSizeBytes)
                    throw new ImageStorageFileTooLargeException(_options.MaxFileSizeBytes);

                if (totalBytes > expectedLength)
                    throw new InvalidDataException("The uploaded file length is invalid.");

                await destination.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
            }

            if (totalBytes == 0 || totalBytes != expectedLength)
                throw new InvalidDataException("The uploaded file is empty or its length is invalid.");
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer, clearArray: true);
        }
    }

    private static async Task CopyFileAsync(string sourcePath, string destinationPath, CancellationToken cancellationToken)
    {
        await using var source = new FileStream(
            sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read,
            BufferSize, FileOptions.Asynchronous | FileOptions.SequentialScan);

        await using var destination = new FileStream(
            destinationPath, FileMode.CreateNew, FileAccess.Write, FileShare.None,
            BufferSize, FileOptions.Asynchronous | FileOptions.SequentialScan);

        await source.CopyToAsync(destination, BufferSize, cancellationToken);
    }

    /// <summary>Encodes the image under the given size ceiling.</summary>
    /// <exception cref="InvalidOperationException">Thrown when the operation is not valid in the current state.</exception>
    private (int Width, int Height) SaveImageWithinSizeLimit(
        SKBitmap image,
        string destinationPath,
        ImageFileFormat format,
        long maxSizeBytes,
        bool optimize,
        CancellationToken cancellationToken)
    {
        if (maxSizeBytes <= 0)
            throw new InvalidOperationException("The configured output image size limit must be greater than zero.");

        const int minimumDimension = 64;
        var candidatePaths = new List<string>();
        var candidateIndex = 0;

        (string Path, long Size) EncodeCandidate(SKBitmap source, int quality, int? maxColors)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var candidatePath = $"{destinationPath}.{candidateIndex++}.candidate";
            candidatePaths.Add(candidatePath);

            if (maxColors is { } colors)
            {
                using var quantized = ImageQuantizer.Quantize(source, colors, dither: true);

                return (candidatePath, SkiaImageEncoder.EncodeToFile(quantized, format, quality, candidatePath));
            }

            return (candidatePath, SkiaImageEncoder.EncodeToFile(source, format, quality, candidatePath));
        }

        string? TryEncodeAtCurrentDimensions(SKBitmap source)
        {
            if (format == ImageFileFormat.Png)
            {
                // With optimization explicitly off, a lossless PNG is tried before any quantization.
                if (!optimize)
                {
                    var losslessCandidate = EncodeCandidate(source, 100, maxColors: null);

                    if (losslessCandidate.Size < maxSizeBytes)
                        return losslessCandidate.Path;
                }

                // Reduce the palette from 256 colours down, to keep the visual loss as low as possible.
                foreach (var maxColors in new[] { PngMaxColors, 128, 64, 32, 16 })
                {
                    var candidate = EncodeCandidate(source, 100, maxColors);

                    if (candidate.Size < maxSizeBytes)
                        return candidate.Path;
                }

                return null;
            }

            var startingQuality = optimize
                ? (format == ImageFileFormat.Jpeg ? _options.JpegQuality : _options.WebPQuality)
                : 95;

            var qualities = new List<int> { Math.Clamp(startingQuality, 30, 100) };

            for (var quality = qualities[0] - 10; quality > 30; quality -= 10)
                qualities.Add(quality);

            if (qualities[^1] != 30)
                qualities.Add(30);

            foreach (var quality in qualities)
            {
                var candidate = EncodeCandidate(source, quality, maxColors: null);

                if (candidate.Size < maxSizeBytes)
                    return candidate.Path;
            }

            return null;
        }

        try
        {
            // First keep the current dimensions and only tune the encoder.
            var selectedPath = TryEncodeAtCurrentDimensions(image);

            if (selectedPath is not null)
            {
                File.Move(selectedPath, destinationPath);

                return (image.Width, image.Height);
            }

            // Quality/colours were not enough, so step the dimensions down.
            var currentMaxDimension = Math.Max(image.Width, image.Height);

            while (currentMaxDimension > minimumDimension)
            {
                var nextMaxDimension = Math.Max(minimumDimension, (int)(currentMaxDimension * 0.85));

                if (nextMaxDimension >= currentMaxDimension)
                    break;

                using var resizedImage = SkiaImageEncoder.ResizeDown(image, nextMaxDimension);

                selectedPath = TryEncodeAtCurrentDimensions(resizedImage);

                if (selectedPath is not null)
                {
                    File.Move(selectedPath, destinationPath);

                    return (resizedImage.Width, resizedImage.Height);
                }

                currentMaxDimension = nextMaxDimension;
            }

            throw new InvalidOperationException(
                $"The image could not be reduced below the configured size limit of {maxSizeBytes} bytes.");
        }
        finally
        {
            foreach (var path in candidatePaths)
                TryDelete(path);
        }
    }

    private static string GetExtension(ImageFileFormat format) => format switch
    {
        ImageFileFormat.Jpeg => ".jpg",
        ImageFileFormat.Png => ".png",
        ImageFileFormat.WebP => ".webp",
        _ => throw new InvalidOperationException("Unsupported image format.")
    };

    private StoragePaths GetPaths(string areaKey)
    {
        var areaDirectoryName = ResolveAreaDirectoryName(areaKey);
        var rootPath = Path.IsPathRooted(_options.RootPath)
            ? Path.GetFullPath(_options.RootPath)
            : Path.GetFullPath(Path.Combine(_environment.ContentRootPath, _options.RootPath));

        return new StoragePaths(
            areaDirectoryName,
            Path.Combine(rootPath, areaDirectoryName, _options.OriginalDirectory),
            Path.Combine(rootPath, areaDirectoryName, _options.ThumbnailDirectory));
    }

    private string ResolveAreaDirectoryName(string areaKey)
    {
        if (string.IsNullOrWhiteSpace(areaKey))
            throw new ArgumentException("An image storage area key is required.", nameof(areaKey));

        foreach (var area in _options.Areas)
        {
            if (!string.Equals(area.Key, areaKey, StringComparison.OrdinalIgnoreCase))
                continue;

            if (!IsSafeDirectoryName(area.Value))
                throw new InvalidOperationException($"The configured directory for '{areaKey}' is invalid.");

            return area.Value;
        }

        throw new InvalidOperationException($"Image storage area '{areaKey}' is not configured.");
    }

    private static bool IsSafeDirectoryName(string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        value is not "." and not ".." &&
        !Path.IsPathRooted(value) &&
        !value.Contains('/') &&
        !value.Contains('\\');

    private static string BuildRelativePath(string area, string directory, string fileName) =>
        $"{area}/{directory}/{fileName}";

    private static void ValidateStoredFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName) ||
            fileName.Contains('/') ||
            fileName.Contains('\\') ||
            !Guid.TryParseExact(Path.GetFileNameWithoutExtension(fileName), "N", out _) ||
            Path.GetExtension(fileName).ToLowerInvariant() is not (".jpg" or ".png" or ".webp"))
        {
            throw new ArgumentException("The stored image file name is invalid.", nameof(fileName));
        }
    }

    private static void Cleanup(params string?[] paths)
    {
        foreach (var path in paths)
            TryDelete(path);
    }

    private static void TryDelete(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return;

        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    /// <summary>Releases the gate that limits concurrent image processing.</summary>
    public void Dispose() => _processingGate.Dispose();

    private sealed record StoragePaths(string AreaDirectoryName, string OriginalDirectoryPath, string ThumbnailDirectoryPath);
    #endregion
}
