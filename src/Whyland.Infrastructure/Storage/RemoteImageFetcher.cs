using SkiaSharp;
using Whyland.Application.Common.Abstractions.Storage;
using Whyland.Infrastructure.Observability;

namespace Whyland.Infrastructure.Storage;

/// <summary>
/// Downloads a provider-published image over HTTP so the avatar pipeline can store it locally.
/// </summary>
/// <remarks>
/// The connection is this process's, not the visitor's, which is the point: the picture is fetched
/// once while the account is created and is then served from the storage root like every other
/// avatar, whatever the visitor's browser can reach.
/// </remarks>
/// <param name="httpClientFactory">Named client factory providing pooled, instrumented connections.</param>
/// <param name="logger">Reports a picture that could not be downloaded.</param>
public sealed class RemoteImageFetcher(
    IHttpClientFactory httpClientFactory,
    ILogger<RemoteImageFetcher> logger) : IRemoteImageFetcher
{
    /// <summary>The largest picture an avatar may be; the storage service applies the same ceiling.</summary>
    private const int MaxBytes = 2 * 1024 * 1024;

    /// <summary>Downloads the image, or answers null when it cannot be used.</summary>
    /// <param name="url">The URL the provider published.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<RemoteImage?> FetchAsync(string url, CancellationToken ct = default)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            return null;
        }

        try
        {
            using var client = httpClientFactory.CreateClient(HttpClientNames.RemoteImages);
            using var response = await client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, ct);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("The provider image answered {StatusCode}.", (int)response.StatusCode);
                return null;
            }

            var fileName = FileNameFor(response.Content.Headers.ContentType?.MediaType);
            if (fileName is null)
            {
                logger.LogWarning("The provider image has an unsupported media type.");
                return null;
            }

            if (response.Content.Headers.ContentLength > MaxBytes)
            {
                logger.LogWarning("The provider image is larger than {MaxBytes} bytes.", MaxBytes);
                return null;
            }

            var bytes = await response.Content.ReadAsByteArrayAsync(ct);

            if (bytes.Length == 0 || bytes.Length > MaxBytes)
            {
                logger.LogWarning("The provider image is empty or larger than {MaxBytes} bytes.", MaxBytes);
                return null;
            }

            return new RemoteImage(
                new MemoryStream(bytes, writable: false),
                fileName,
                response.Content.Headers.ContentType!.MediaType!,
                bytes.Length,
                IsGeneratedLetterAvatar(bytes));
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or OperationCanceledException)
        {
            // The picture is secondary data: a slow or unreachable provider must not fail a sign-in.
            logger.LogWarning(ex, "The provider image could not be downloaded.");
            return null;
        }
    }

    /// <summary>
    /// Tells whether a downloaded picture is the letter picture a provider draws for an account that
    /// has no picture of its own, rather than a photograph the person chose.
    /// <para>
    /// Google publishes that picture under the same claim as a real one and no longer marks it as
    /// default, so the image itself is the only thing that separates them: a flat background with one
    /// glyph is painted from a handful of colours, while a photograph spreads over hundreds, even on a
    /// plain studio backdrop. Bytes that cannot be decoded are treated as a real picture — the storage
    /// pipeline re-validates whatever is stored anyway.
    /// </para>
    /// </summary>
    /// <param name="bytes">The downloaded image.</param>
    private static bool IsGeneratedLetterAvatar(byte[] bytes)
    {
        try
        {
            using var stream = new MemoryStream(bytes, writable: false);
            using var codec = SKCodec.Create(stream);

            if (codec is null || codec.Info.Width < 16 || codec.Info.Height < 16)
                return false;

            var info = new SKImageInfo(
                codec.Info.Width, codec.Info.Height, SKColorType.Rgba8888, SKAlphaType.Premul);

            using var bitmap = new SKBitmap(info);

            if (codec.GetPixels(info, bitmap.GetPixels()) != SKCodecResult.Success)
                return false;

            var step = Math.Max(1, Math.Max(info.Width, info.Height) / 64);
            var buckets = new Dictionary<int, int>();
            var samples = 0;

            for (var y = 0; y < info.Height; y += step)
            {
                for (var x = 0; x < info.Width; x += step)
                {
                    var pixel = bitmap.GetPixel(x, y);

                    // Four bits per channel: enough to keep a photograph's variety, coarse enough to
                    // fold the compression noise around a glyph edge into the flat colour it borders.
                    var bucket = (pixel.Red >> 4) << 8 | (pixel.Green >> 4) << 4 | (pixel.Blue >> 4);

                    buckets[bucket] = buckets.GetValueOrDefault(bucket) + 1;
                    samples++;
                }
            }

            return samples > 0
                && buckets.Count <= 24
                && buckets.Values.Max() >= samples * 0.35;
        }
        catch (Exception)
        {
            // A picture that cannot be inspected is kept: a missing avatar is worse than a shared one.
            return false;
        }
    }

    /// <summary>
    /// The upload file name for a media type, or null when the image pipeline does not accept it.
    /// The extension has to agree with the bytes, because the upload validator re-decodes them.
    /// </summary>
    /// <param name="mediaType">The media type the provider answered with.</param>
    private static string? FileNameFor(string? mediaType) => mediaType switch
    {
        "image/png" => "provider-avatar.png",
        "image/jpeg" => "provider-avatar.jpg",
        _ => null,
    };
}
