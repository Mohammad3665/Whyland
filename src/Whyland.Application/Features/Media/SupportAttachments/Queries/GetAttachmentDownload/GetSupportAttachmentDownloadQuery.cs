namespace Whyland.Application.Features.Media.SupportAttachments.Queries.GetAttachmentDownload;

/// <summary>Authorizes and opens a protected support ticket attachment for streaming.</summary>
/// <param name="AttachmentId">Requested attachment identifier.</param>
/// <param name="UserId">Signed-in caller identifier, if any.</param>
/// <param name="IsSupportStaff">True when the caller holds <c>ticket.view</c>.</param>
public sealed record GetSupportAttachmentDownloadQuery(
    TicketAttachmentId AttachmentId,
    UserId? UserId,
    bool IsSupportStaff) : IQuery<SupportAttachmentFile>;
