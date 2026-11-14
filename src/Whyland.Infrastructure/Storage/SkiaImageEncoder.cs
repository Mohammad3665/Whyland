using SkiaSharp;

namespace Whyland.Infrastructure.Storage;

/// <summary>
/// The SKia encode/resize primitives the image pipeline is built from (s8.3.2).
/// </summary>
/// <remarks>
/// Kept in one place so the size-limit ladder in <see cref="LocalImageStorageService"/> reads as
/// policy rather than as codec code. Skia's encoders never copy EXIF or IPTC metadata from the
/// decoded bitmap, which is exactly what the pipeline wants: the stored file carries pixels only.
/// </remarks>
internal static class SkiaImageEncoder
{
    /// <summary>
    /// Encodes a bitmap to a file and returns the bytes written.
    /// </summary>
    /// <param name="bitmap">The image to encode.</param>
    /// <param name="format">The output format.</param>
    /// <param name="quality">Encoder quality for lossy formats (0–100).</param>
    /// <param name="path">Destination path; the caller has already chosen it.</param>
    /// <returns>The size of the written file in bytes.</returns>
    public static long EncodeToFile(SKBitmap bitmap, ImageFileFormat format, int quality, string path)
    {
        using var image = SKImage.FromBitmap(bitmap);

        var encodedFormat = format switch
        {
            ImageFileFormat.Jpeg => SKEncodedImageFormat.Jpeg,
            ImageFileFormat.Png => SKEncodedImageFormat.Png,
            ImageFileFormat.WebP => SKEncodedImageFormat.Webp,
            _ => throw new InvalidOperationException("Unsupported image format.")
        };

        using var data = image.Encode(encodedFormat, Math.Clamp(quality, 0, 100))
            ?? throw new InvalidOperationException($"The {format} encoder is not available in this build.");

        using var stream = new FileStream(
            path,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            81920,
            FileOptions.SequentialScan);

        data.SaveTo(stream);
        stream.Flush();

        return stream.Position;
    }

    /// <summary>
    /// Returns a copy of the bitmap scaled so its longer edge is at most
    /// <paramref name="maxDimension"/>; never upscales. The source is left untouched, so the original
    /// image can still be used for the thumbnail and for a later attempt at a larger size.
    /// </summary>
    /// <param name="source">The image to scale.</param>
    /// <param name="maxDimension">Longest allowed edge, in pixels.</param>
    public static SKBitmap ResizeDown(SKBitmap source, int maxDimension)
    {
        var longestEdge = Math.Max(source.Width, source.Height);

        var scale = longestEdge <= maxDimension || maxDimension <= 0
            ? 1f
            : (float)maxDimension / longestEdge;

        var width = Math.Max(1, (int)MathF.Round(source.Width * scale));
        var height = Math.Max(1, (int)MathF.Round(source.Height * scale));

        if (width == source.Width && height == source.Height)
            return source.Copy();

        // Mitchell is the closest high-quality filter Skia offers to the Lanczos resampling the
        // previous pipeline used: no ringing on photos, no aliasing on line art.
        var resized = source.Resize(
            new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul),
            new SKSamplingOptions(SKCubicResampler.Mitchell));

        return resized ?? throw new InvalidOperationException("The image could not be resized.");
    }
}
