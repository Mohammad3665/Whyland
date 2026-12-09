using Whyland.Application.Features.Media.EpisodeAttachments.Queries.GetAttachmentDownload;
using Whyland.Application.Features.Media.Episodes.Queries.GetEpisodeVideo;
using Whyland.Application.Features.Media.SupportAttachments.Queries.GetAttachmentDownload;
using Whyland.Domain.Model.Catalog.Episode.Identifiers;
using Whyland.Domain.Model.Catalog.EpisodeAttachment.Identifiers;
using Whyland.Domain.Model.Support.TicketAttachment.Identifiers;
using Whyland.Shared.Errors;

namespace Whyland.Web.Controllers;

/// <summary>The only public way to reach a protected media file.</summary>
/// <param name="dispatcher">The interface used to dispatch the media queries.</param>
/// <param name="currentUserService">Resolves the signed-in account, or null for an anonymous caller.</param>
/// <param name="authorizationService">Checks the course-management permission that grants staff preview.</param>
// Playback is a per-object endpoint a signed-in caller can loop; the budget is per caller, not per
// episode, so a whole course still fits inside one window.
[EnableRateLimiting(RateLimitingExtensions.MediaPolicy)]
public sealed class MediaController(
    IDispatcher dispatcher,
    ICurrentUserService currentUserService,
    IAuthorizationService authorizationService) : Controller
{
    /// <summary>Streams the protected MP4 of an episode. The response is private and never cached; range requests are handled by the file result so the player can seek.</summary>
    /// <param name="id">The episode identifier from the route.</param>
    /// <param name="ct">A token to cancel the request.</param>
    /// <returns>The video stream, or a 403/404/500 when access or lookup fails.</returns>
    [HttpGet("media/episodes/{id:long}/video")]
    public async Task<IActionResult> EpisodeVideo(long id, CancellationToken ct)
    {
        var result = await dispatcher.Send(
            new GetEpisodeVideoQuery(
                EpisodeId.From(id),
                currentUserService.UserId,
                await IsStaffAsync()),
            ct);

        if (result.IsFailure)
            return MediaError(result.Error);

        var source = result.Data!;

        // An external video is authorized exactly like a stored one; the browser is then sent to the
        // host. The URL is re-validated here so a hand-edited row can never redirect anywhere else.
        if (source.IsExternal)
        {
            if (!Uri.TryCreate(source.ExternalUrl, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                return NotFound();
            }

            SetProtectedHeaders();
            return Redirect(source.ExternalUrl!);
        }

        if (source.File is null)
            return NotFound();

        return MediaFile(source.File.Content, "video/mp4");
    }

    /// <summary>Streams one protected attachment with its stored download name. The response is private and never cached.</summary>
    /// <param name="id">The attachment identifier from the route.</param>
    /// <param name="ct">A token to cancel the request.</param>
    /// <returns>The attachment stream, or a 403/404/500 when access or lookup fails.</returns>
    [HttpGet("media/attachments/{id:long}")]
    public async Task<IActionResult> Attachment(long id, CancellationToken ct)
    {
        var result = await dispatcher.Send(
            new GetEpisodeAttachmentDownloadQuery(
                EpisodeAttachmentId.From(id),
                currentUserService.UserId,
                await IsStaffAsync()),
            ct);

        if (result.IsFailure)
            return MediaError(result.Error);

        var file = result.Data!;

        SetProtectedHeaders();
        return File(
            file.Content,
            file.ContentType,
            file.FileName,
            enableRangeProcessing: true);
    }

    /// <summary>Streams one protected support ticket attachment after verifying ticket ownership or <c>ticket.view</c> permission.</summary>
    /// <param name="id">Support attachment identifier from the route.</param>
    /// <param name="ct">A token to cancel the request.</param>
    /// <returns>The attachment stream, or 403/404/500 on access or lookup failure.</returns>
    [HttpGet("media/support/{id:long}")]
    public async Task<IActionResult> SupportAttachment(long id, CancellationToken ct)
    {
        var isSupportStaff = (await authorizationService.AuthorizeAsync(User, null, Permissions.Tickets.View)).Succeeded;
        var result = await dispatcher.Send(
            new GetSupportAttachmentDownloadQuery(
                TicketAttachmentId.From(id),
                currentUserService.UserId,
                isSupportStaff),
            ct);

        if (result.IsFailure)
            return MediaError(result.Error);

        var file = result.Data!;

        SetProtectedHeaders();
        return File(
            file.Content,
            file.ContentType,
            file.FileName,
            enableRangeProcessing: true);
    }

    /// <summary>Whether the caller may preview protected material as staff. The page gate is not enough: this endpoint is outside the admin area, so the permission is checked here again.</summary>
    /// <returns>True when the caller may preview protected material.</returns>
    private async Task<bool> IsStaffAsync()
        => (await authorizationService.AuthorizeAsync(User, null, Permissions.Courses.View)).Succeeded;

    /// <summary>Builds the streaming response of a video file with the required headers.</summary>
    /// <param name="content">The stream to read.</param>
    /// <param name="contentType">The content type.</param>
    /// <returns>The streaming response of the video file.</returns>
    private FileStreamResult MediaFile(Stream content, string contentType)
    {
        SetProtectedHeaders();
        return File(content, contentType, enableRangeProcessing: true);
    }

    /// <summary>Marks the response as private and uncacheable and forbids content sniffing, so a shared cache never stores protected material and a browser never reinterprets it.</summary>
    private void SetProtectedHeaders()
    {
        Response.Headers.CacheControl = "private, no-store";
        Response.Headers.XContentTypeOptions = "nosniff";
        // A known URL must not become an embeddable asset on another origin. The player, admin
        // preview and download all run on this origin, so same-origin is the narrowest policy.
        Response.Headers["Cross-Origin-Resource-Policy"] = "same-origin";
    }

    /// <summary>Maps an application failure to the matching status code. Details stay in the logs; the body carries no path or storage information.</summary>
    /// <param name="error">The failure returned by the media query.</param>
    /// <returns>The status-code response for the failure.</returns>
    private IActionResult MediaError(Error error) => error.Type switch
    {
        ErrorType.NotFound => NotFound(),
        ErrorType.Forbidden => StatusCode(StatusCodes.Status403Forbidden),
        ErrorType.Unauthorized => StatusCode(StatusCodes.Status401Unauthorized),
        _ => StatusCode(StatusCodes.Status500InternalServerError),
    };
}
