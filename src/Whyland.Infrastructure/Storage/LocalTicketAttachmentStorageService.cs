using System.Buffers;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Whyland.Application.Common.Abstractions.Storage;
using Whyland.Application.Common.Options;
using Whyland.Domain.Common.Errors;

namespace Whyland.Infrastructure.Storage;

/// <summary>Local protected disk storage for support-ticket attachments (images and PDFs), validating file size, allowlisted extensions, and binary magic bytes.</summary>
public sealed class LocalTicketAttachmentStorageService(
    IOptions<SupportOptions> options,
    IHostEnvironment environment,
    ILogger<LocalTicketAttachmentStorageService> logger) : ITicketAttachmentStorageService
{
    private const int BufferSize = 81920;

    private static readonly Dictionary<string, string> CanonicalMediaTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".webp"] = "image/webp",
        [".pdf"] = "application/pdf",
    };

    private readonly SupportOptions _options = options.Value;
    private readonly SemaphoreSlim _processingGate = new(1, 1);

    /// <inheritdoc />
    public async Task<Result<StoredFile>> SaveAsync(
        Stream content,
        string fileName,
        string? contentType,
        long contentLength,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);

        await _processingGate.WaitAsync(ct);

        try
        {
            return await SaveCoreAsync(content, fileName, contentLength, ct);
        }
        catch (ImageStorageFileTooLargeException)
        {
            return Result<StoredFile>.Failure(SystemErrors.AttachmentTooLarge());
        }
        catch (InvalidDataException ex)
        {
            logger.LogInformation(ex, "Rejected an invalid support ticket attachment upload ({DeclaredLength} declared bytes).", contentLength);
            return Result<StoredFile>.Failure(SystemErrors.AttachmentNotAllowed());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or NotSupportedException)
        {
            logger.LogError(ex, "Storing a support ticket attachment failed.");
            return Result<StoredFile>.Failure(SystemErrors.AttachmentStorageFailed());
        }
        finally
        {
            _processingGate.Release();
        }
    }

    /// <inheritdoc />
    public Task<Result> DeleteAsync(string storagePath, CancellationToken ct = default)
    {
        var directory = NormalizedDirectory();
        if (!ProtectedStorageKeys.IsValid(storagePath, directory))
            return Task.FromResult(Result.Failure(SystemErrors.AttachmentStorageFailed()));

        try
        {
            File.Delete(Path.Combine(ResolveRoot(), Normalize(storagePath)));
            return Task.FromResult(Result.Success());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            logger.LogWarning(ex, "Deleting support attachment {StoragePath} failed.", storagePath);
            return Task.FromResult(Result.Failure(SystemErrors.AttachmentStorageFailed()));
        }
    }

    /// <inheritdoc />
    public Task<Result<VideoFileStream>> OpenAsync(string storagePath, CancellationToken ct = default)
    {
        var directory = NormalizedDirectory();
        if (!ProtectedStorageKeys.IsValid(storagePath, directory))
            return Task.FromResult(Result<VideoFileStream>.Failure(SystemErrors.AttachmentStorageFailed()));

        try
        {
            var path = Path.Combine(ResolveRoot(), Normalize(storagePath));
            var info = new FileInfo(path);
            if (!info.Exists || info.Length <= 0)
            {
                logger.LogWarning("Opening support attachment {StoragePath} failed: the file is missing or empty.", storagePath);
                return Task.FromResult(Result<VideoFileStream>.Failure(SystemErrors.AttachmentStorageFailed()));
            }

            var stream = new FileStream(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                BufferSize,
                FileOptions.Asynchronous | FileOptions.SequentialScan);

            return Task.FromResult(Result<VideoFileStream>.Success(new VideoFileStream(stream, info.Length)));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            logger.LogError(ex, "Opening support attachment {StoragePath} for download failed.", storagePath);
            return Task.FromResult(Result<VideoFileStream>.Failure(SystemErrors.AttachmentStorageFailed()));
        }
    }

    /// <inheritdoc />
    public string SanitizeFileName(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return string.Empty;

        var name = Path.GetFileName(fileName.Trim());
        var safe = new string(name.Where(c => !char.IsControl(c)).ToArray()).Trim();

        return safe.Length > TicketAttachment.MaxFileNameLength
            ? safe[..TicketAttachment.MaxFileNameLength]
            : safe;
    }

    private async Task<Result<StoredFile>> SaveCoreAsync(
        Stream content,
        string fileName,
        long contentLength,
        CancellationToken ct)
    {
        var directorySegment = NormalizedDirectory();
        var attachmentDirectory = Path.Combine(ResolveRoot(), directorySegment);
        Directory.CreateDirectory(attachmentDirectory);

        if (contentLength <= 0)
            throw new InvalidDataException("The uploaded file size is invalid.");

        if (contentLength > _options.MaxAttachmentSizeBytes)
            throw new ImageStorageFileTooLargeException(_options.MaxAttachmentSizeBytes);

        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (string.IsNullOrEmpty(extension) ||
            !_options.AllowedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase) ||
            !CanonicalMediaTypes.TryGetValue(extension, out var canonicalMediaType))
        {
            throw new InvalidDataException("The file extension is not on the support attachment allowlist.");
        }

        var storedFileName = $"{Guid.NewGuid():N}{extension}";
        var tempPath = Path.Combine(attachmentDirectory, $".{storedFileName}.upload.tmp");
        var finalPath = Path.Combine(attachmentDirectory, storedFileName);

        try
        {
            var storedLength = await CopyToBoundedFileAsync(content, tempPath, contentLength, ct);
            await ValidateSignatureAsync(tempPath, extension, ct);
            File.Move(tempPath, finalPath);

            return Result<StoredFile>.Success(
                new StoredFile($"{directorySegment}/{storedFileName}", storedLength, canonicalMediaType));
        }
        finally
        {
            TryDelete(tempPath);
        }
    }

    private static async Task ValidateSignatureAsync(string path, string extension, CancellationToken ct)
    {
        await using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            BufferSize,
            FileOptions.Asynchronous | FileOptions.SequentialScan);

        var header = new byte[12];
        var total = 0;
        while (total < header.Length)
        {
            var read = await stream.ReadAsync(header.AsMemory(total), ct);
            if (read == 0)
                break;

            total += read;
        }

        var valid = extension switch
        {
            ".pdf" => total >= 4 && header.AsSpan(0, 4).SequenceEqual("%PDF"u8),
            ".png" => total >= 8 && header.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
            ".jpg" or ".jpeg" => total >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".webp" => total >= 12 && header.AsSpan(0, 4).SequenceEqual("RIFF"u8) && header.AsSpan(8, 4).SequenceEqual("WEBP"u8),
            _ => false,
        };

        if (!valid)
            throw new InvalidDataException("The binary file signature does not match the declared extension.");
    }

    private async Task<long> CopyToBoundedFileAsync(
        Stream source,
        string destinationPath,
        long expectedLength,
        CancellationToken ct)
    {
        var buffer = ArrayPool<byte>.Shared.Rent(BufferSize);
        long totalBytes = 0;

        try
        {
            await using (var destination = new FileStream(
                destinationPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                BufferSize,
                FileOptions.Asynchronous))
            {
                while (true)
                {
                    var bytesRead = await source.ReadAsync(buffer.AsMemory(0, BufferSize), ct);
                    if (bytesRead == 0)
                        break;

                    totalBytes += bytesRead;

                    if (totalBytes > _options.MaxAttachmentSizeBytes)
                        throw new ImageStorageFileTooLargeException(_options.MaxAttachmentSizeBytes);

                    if (totalBytes > expectedLength)
                        throw new InvalidDataException("The uploaded file is longer than declared.");

                    await destination.WriteAsync(buffer.AsMemory(0, bytesRead), ct);
                }

                await destination.FlushAsync(ct);
            }

            if (totalBytes == 0 || totalBytes != expectedLength)
                throw new InvalidDataException("The uploaded file is empty or its length does not match the request.");

            return totalBytes;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer, clearArray: true);
        }
    }

    private string NormalizedDirectory() =>
        string.IsNullOrWhiteSpace(_options.AttachmentDirectory) ? "support" : _options.AttachmentDirectory.Trim().Trim('/', '\\');

    private string ResolveRoot() => ProtectedStorageKeys.ResolveRootPath(_options.RootPath, environment);

    private static string Normalize(string key) => key.Trim().Replace('\\', '/');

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
}
