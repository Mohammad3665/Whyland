using Whyland.Application.Common.Abstractions.Storage;

namespace Whyland.Infrastructure.Storage;

/// <summary>
/// Downloads a provider-published image over HTTP so the avatar pipeline can store it locally.
/// </summary>
/// <remarks>
/// The connection is this process's, not the visitor's, which is the point: the picture is fetched
/// once while the account is created and is then served from the storage root like every other
/// avatar, whatever the visitor's browser can reach.
/// </remarks>
/// <param name="logger">Reports a picture that could not be downloaded.</param>
public sealed class RemoteImageFetcher(ILogger<RemoteImageFetcher> logger) : IRemoteImageFetcher
{
    /// <summary>The largest picture an avatar may be; the storage service applies the same ceiling.</summary>
    private const int MaxBytes = 2 * 1024 * 1024;

    /// <summary>One client serves the process, so its connection pool survives a sign-in.</summary>
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(8) };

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
            using var response = await Client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, ct);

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

            return new RemoteImage(new MemoryStream(bytes, writable: false), fileName, response.Content.Headers.ContentType!.MediaType!, bytes.Length);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or OperationCanceledException)
        {
            // The picture is secondary data: a slow or unreachable provider must not fail a sign-in.
            logger.LogWarning(ex, "The provider image could not be downloaded.");
            return null;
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
