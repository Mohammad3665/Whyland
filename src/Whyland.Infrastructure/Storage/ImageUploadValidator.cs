using Microsoft.Extensions.Options;
using SkiaSharp;

namespace Whyland.Infrastructure.Storage;

/// <summary>Validates uploaded images before anything is published: the extension, the declared content type, the binary signature and finally a real decode.</summary>
public sealed class ImageUploadValidator(IOptions<LocalImageStorageOptions> options)
{
    private readonly LocalImageStorageOptions _options = options.Value;

    #region Helpers
    private static readonly Dictionary<string, ImageFileFormat> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = ImageFileFormat.Jpeg,
        [".jpeg"] = ImageFileFormat.Jpeg,
        [".png"] = ImageFileFormat.Png,
        [".webp"] = ImageFileFormat.WebP
    };

    private static readonly Dictionary<ImageFileFormat, string[]> KnownContentTypes = new()
    {
        [ImageFileFormat.Jpeg] = ["image/jpeg", "application/octet-stream"],
        [ImageFileFormat.Png] = ["image/png", "application/octet-stream"],
        [ImageFileFormat.WebP] = ["image/webp", "application/octet-stream"]
    };

    /// <summary>Checks the extension, declared content type, binary signature and image structure, and decodes the image at most <c>MaxOriginalDimension</c> on its longer edge.</summary>
    /// <param name="filePath">The downloaded upload to validate.</param>
    /// <param name="fileName">The original file name, used for the extension.</param>
    /// <param name="contentType">The declared content type, when the transport provided one.</param>
    /// <param name="cancellationToken">A token to cancel the read.</param>
    /// <returns>The decoded, orientation-corrected image.</returns>
    /// <exception cref="InvalidDataException">The upload is not one of the supported image formats.</exception>
    internal async Task<ValidatedImage> ValidateAndLoadAsync(
        string filePath,
        string fileName,
        string? contentType,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            throw new InvalidDataException("The uploaded file name is required.");

        var extension = Path.GetExtension(fileName);

        if (!SupportedExtensions.TryGetValue(extension, out var extensionFormat))
            throw new InvalidDataException("Only JPG, JPEG, PNG and WebP images are supported.");

        ValidateContentType(contentType, extensionFormat);

        var detectedFormat = await DetectFormatAsync(filePath, cancellationToken);

        if (detectedFormat != extensionFormat)
            throw new InvalidDataException("The file extension does not match the actual image format.");

        await using var stream = new FileStream(
            filePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            81920,
            FileOptions.Asynchronous | FileOptions.SequentialScan);

        using var codec = SKCodec.Create(stream);

        if (codec is null)
            throw new InvalidDataException("The uploaded file is not a valid image.");

        // The container's own opinion must match the signature; otherwise the extension is a lie.
        if (MapFormat(codec.EncodedFormat) != detectedFormat)
            throw new InvalidDataException("The decoded image format does not match the detected format.");

        var sourceWidth = codec.Info.Width;
        var sourceHeight = codec.Info.Height;

        // Dimensions come from the header, so an oversized file is refused before its pixels are
        // decoded and before any memory is committed to them.
        ValidateDimensions(sourceWidth, sourceHeight);

        var targetSize = GetDecodeSize(codec, sourceWidth, sourceHeight);
        var imageInfo = new SKImageInfo(targetSize.Width, targetSize.Height, SKColorType.Rgba8888, SKAlphaType.Premul);
        var decoded = new SKBitmap(imageInfo);

        SKCodecResult decodeResult;

        try
        {
            decodeResult = codec.GetPixels(imageInfo, decoded.GetPixels());
        }
        catch (Exception ex) when (IsInvalidImageException(ex))
        {
            decoded.Dispose();
            throw new InvalidDataException("The uploaded file could not be decoded as a valid image.", ex);
        }

        if (decodeResult != SKCodecResult.Success)
        {
            decoded.Dispose();
            throw new InvalidDataException("The uploaded file could not be decoded as a valid image.");
        }

        SKBitmap oriented;

        try
        {
            oriented = ApplyOrigin(decoded, codec.EncodedOrigin);
        }
        catch
        {
            decoded.Dispose();
            throw;
        }

        try
        {
            ValidateDimensions(oriented.Width, oriented.Height);
        }
        catch
        {
            oriented.Dispose();
            throw;
        }

        return new ValidatedImage(oriented, detectedFormat, sourceWidth, sourceHeight);
    }

    /// <summary>Chooses the decode size: the source dimensions, or the same aspect ratio scaled so the longer edge fits <c>MaxOriginalDimension</c>. Never upscale.</summary>
    /// <param name="codec">The open codec, which knows the scaling it supports.</param>
    /// <param name="sourceWidth">Width of the source file.</param>
    /// <param name="sourceHeight">Height of the source file.</param>
    /// <returns>The size the image is decoded at.</returns>
    private SKSizeI GetDecodeSize(SKCodec codec, int sourceWidth, int sourceHeight)
    {
        var longestEdge = Math.Max(sourceWidth, sourceHeight);

        if (longestEdge <= _options.MaxOriginalDimension)
            return new SKSizeI(sourceWidth, sourceHeight);

        var scale = (float)_options.MaxOriginalDimension / longestEdge;
        var scaled = codec.GetScaledDimensions(scale);

        // A codec that cannot scale still has to produce something usable; fall back to full size and
        // let the encoder's dimension step take it down instead of storing a zero-sized image.
        return scaled.Width > 0 && scaled.Height > 0
            ? scaled
            : new SKSizeI(sourceWidth, sourceHeight);
    }

    /// <summary>Rotates or mirrors the decoded bitmap into the orientation the EXIF metadata described, so the stored file looks right in a browser that ignores EXIF.</summary>
    /// <param name="source">The decoded bitmap.</param>
    /// <param name="origin">The orientation read from the file.</param>
    /// <returns>The bitmap rotated into the orientation the EXIF data describes.</returns>
    private static SKBitmap ApplyOrigin(SKBitmap source, SKEncodedOrigin origin)
    {
        var swapsSides = origin is
            SKEncodedOrigin.LeftTop or
            SKEncodedOrigin.RightTop or
            SKEncodedOrigin.RightBottom or
            SKEncodedOrigin.LeftBottom;

        var info = new SKImageInfo(
            swapsSides ? source.Height : source.Width,
            swapsSides ? source.Width : source.Height,
            source.ColorType,
            source.AlphaType);

        var target = new SKBitmap(info);

        using (var canvas = new SKCanvas(target))
        {
            canvas.Clear(SKColors.Transparent);

            switch (origin)
            {
                case SKEncodedOrigin.TopRight:
                    canvas.Translate(source.Width, 0);
                    canvas.Scale(-1, 1);
                    break;

                case SKEncodedOrigin.BottomRight:
                    canvas.Translate(source.Width, source.Height);
                    canvas.RotateDegrees(180);
                    break;

                case SKEncodedOrigin.BottomLeft:
                    canvas.Translate(0, source.Height);
                    canvas.Scale(1, -1);
                    break;

                case SKEncodedOrigin.RightTop:
                    canvas.Translate(source.Height, 0);
                    canvas.RotateDegrees(90);
                    break;

                case SKEncodedOrigin.LeftBottom:
                    canvas.Translate(0, source.Width);
                    canvas.RotateDegrees(-90);
                    break;

                case SKEncodedOrigin.LeftTop:
                    // Transpose: a quarter turn followed by a horizontal mirror.
                    canvas.Translate(source.Height, 0);
                    canvas.RotateDegrees(90);
                    canvas.Translate(source.Height, 0);
                    canvas.Scale(-1, 1);
                    break;

                case SKEncodedOrigin.RightBottom:
                    // Transverse: a quarter turn followed by a vertical mirror.
                    canvas.Translate(source.Height, 0);
                    canvas.RotateDegrees(90);
                    canvas.Translate(0, source.Width);
                    canvas.Scale(1, -1);
                    break;
            }

            // Orientation is a 1:1 pixel move, so nearest sampling is both correct and fastest.
            canvas.DrawBitmap(source, 0, 0, new SKSamplingOptions(SKFilterMode.Nearest), paint: null);
            canvas.Flush();
        }

        source.Dispose();

        return target;
    }

    /// <summary>Matches the declared content type to the format the extension promises.</summary>
    /// <param name="contentType">The content type.</param>
    /// <param name="format">The format.</param>
    /// <exception cref="InvalidDataException">Thrown when the stored or uploaded data is not valid.</exception>
    private static void ValidateContentType(string? contentType, ImageFileFormat format)
    {
        if (string.IsNullOrWhiteSpace(contentType))
            return;

        var mediaType = contentType.Split(';', 2)[0].Trim();

        if (!KnownContentTypes[format].Contains(mediaType, StringComparer.OrdinalIgnoreCase))
            throw new InvalidDataException("The content type does not match the file extension.");
    }

    /// <summary>Detects the image format from the file's binary signature.</summary>
    /// <param name="filePath">The file path.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <exception cref="InvalidDataException">Thrown when the stored or uploaded data is not valid.</exception>
    /// <returns>The format detected from the file signature.</returns>
    private static async Task<ImageFileFormat> DetectFormatAsync(
        string filePath,
        CancellationToken cancellationToken)
    {
        var header = new byte[12];

        await using var stream = new FileStream(
            filePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            4096,
            FileOptions.Asynchronous | FileOptions.SequentialScan);

        var bytesRead = 0;

        while (bytesRead < header.Length)
        {
            var count = await stream.ReadAsync(header.AsMemory(bytesRead), cancellationToken);

            if (count == 0)
                break;

            bytesRead += count;
        }

        if (bytesRead >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
        {
            return ImageFileFormat.Jpeg;
        }

        if (bytesRead >= 8 &&
            header.AsSpan(0, 8).SequenceEqual(
                new byte[]
                {
                    0x89, 0x50, 0x4E, 0x47,
                    0x0D, 0x0A, 0x1A, 0x0A
                }))
        {
            return ImageFileFormat.Png;
        }

        if (bytesRead >= 12 && header.AsSpan(0, 4).SequenceEqual("RIFF"u8) && header.AsSpan(8, 4).SequenceEqual("WEBP"u8))
            return ImageFileFormat.WebP;

        throw new InvalidDataException("The file signature is not a supported image format.");
    }

    /// <summary>Enforces the configured dimension and pixel-count limits.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <exception cref="InvalidDataException">Thrown when the stored or uploaded data is not valid.</exception>
    private void ValidateDimensions(int width, int height)
    {
        if (width <= 0 ||
            height <= 0 ||
            width > _options.MaxImageWidth ||
            height > _options.MaxImageHeight ||
            (long)width * height > _options.MaxImagePixels)
        {
            throw new InvalidDataException("The image dimensions exceed the allowed limits.");
        }
    }

    /// <summary>Maps the codec's format onto the formats this application accepts.</summary>
    /// <param name="format">The format the codec reports.</param>
    /// <exception cref="InvalidDataException">Thrown when the stored or uploaded data is not valid.</exception>
    /// <returns>The accepted format matching the codec, or unknown when it has none.</returns>
    private static ImageFileFormat MapFormat(SKEncodedImageFormat format) => format switch
    {
        SKEncodedImageFormat.Jpeg => ImageFileFormat.Jpeg,
        SKEncodedImageFormat.Png => ImageFileFormat.Png,
        SKEncodedImageFormat.Webp => ImageFileFormat.WebP,
        _ => throw new InvalidDataException("The decoded image format is not supported."),
    };

    private static bool IsInvalidImageException(Exception ex) =>
        ex is ArgumentException or FormatException or OverflowException or InvalidOperationException;
    #endregion
}

/// <summary>The image formats proven by the file signature and accepted by the validator.</summary>
internal enum ImageFileFormat
{
    Jpeg,
    Png,
    WebP
}
