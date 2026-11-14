using SkiaSharp;

namespace Whyland.Infrastructure.Storage;

/// <summary>
/// A decoded image plus the format proven by the file signature (s8.3.1).
/// </summary>
/// <remarks>
/// The source dimensions are those of the file before decoding and resizing, so the service can
/// decide whether a resize was needed. The decoded bitmap is owned by this instance until it is
/// disposed, and it is already rotated to the orientation the EXIF metadata asked for.
/// </remarks>
/// <param name="image">The decoded, orientation-corrected bitmap.</param>
/// <param name="format">The format proven by the file signature.</param>
/// <param name="sourceWidth">Width of the source file before decoding and resizing.</param>
/// <param name="sourceHeight">Height of the source file before decoding and resizing.</param>
internal sealed class ValidatedImage(SKBitmap image, ImageFileFormat format, int sourceWidth, int sourceHeight)
    : IDisposable
{
    /// <summary>The decoded bitmap the storage service processes.</summary>
    public SKBitmap Image { get; } = image;

    /// <summary>The image format, discovered from the bytes rather than from the name.</summary>
    public ImageFileFormat Format { get; } = format;

    /// <summary>Width of the source file before decoding and resizing.</summary>
    public int SourceWidth { get; } = sourceWidth;

    /// <summary>Height of the source file before decoding and resizing.</summary>
    public int SourceHeight { get; } = sourceHeight;

    /// <inheritdoc />
    public void Dispose() => Image.Dispose();
}
