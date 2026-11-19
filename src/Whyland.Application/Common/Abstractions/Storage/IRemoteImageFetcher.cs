namespace Whyland.Application.Common.Abstractions.Storage;

/// <summary>
/// Downloads an image a third party published at a URL — the profile picture Google releases with a
/// sign-in — so the image pipeline can store it on this server instead of hotlinking another origin.
/// <para>
/// Hotlinking ties every page view to the provider's CDN: a browser that cannot reach it (or that
/// blocks third-party images) shows a broken picture, and the URL is not permanent either.
/// </para>
/// </summary>
public interface IRemoteImageFetcher
{
    /// <summary>
    /// Downloads the image behind an absolute http(s) URL.
    /// </summary>
    /// <param name="url">The URL the provider published.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// The bytes shaped like an upload, or null when the URL is not usable, the answer is not a
    /// supported image, or it is larger than an avatar may be. A null is never an error: the caller
    /// falls back to what it had.
    /// </returns>
    Task<RemoteImage?> FetchAsync(string url, CancellationToken ct = default);
}

/// <summary>
/// An image downloaded from a provider, shaped like the uploads the storage service accepts.
/// </summary>
/// <param name="Content">The downloaded bytes; owned by the caller.</param>
/// <param name="FileName">A file name whose extension matches <paramref name="ContentType"/>.</param>
/// <param name="ContentType">The media type the provider answered with.</param>
/// <param name="Length">Number of downloaded bytes.</param>
/// <param name="IsGeneratedPlaceholder">
/// True when the bytes are the letter picture a provider generates for an account that has no picture
/// of its own rather than a photograph the person chose.
/// </param>
public sealed record RemoteImage(
    Stream Content,
    string FileName,
    string ContentType,
    long Length,
    bool IsGeneratedPlaceholder = false);
