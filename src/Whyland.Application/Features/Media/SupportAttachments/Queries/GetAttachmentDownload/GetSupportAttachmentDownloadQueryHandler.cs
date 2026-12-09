namespace Whyland.Application.Features.Media.SupportAttachments.Queries.GetAttachmentDownload;

/// <summary>Handles <see cref="GetSupportAttachmentDownloadQuery"/> by verifying ticket ownership or staff permission before touching disk.</summary>
public sealed class GetSupportAttachmentDownloadQueryHandler(
    IUnitOfWork unitOfWork,
    ITicketAttachmentStorageService attachmentStorage,
    ILogger<GetSupportAttachmentDownloadQueryHandler> logger)
    : IQueryHandler<GetSupportAttachmentDownloadQuery, SupportAttachmentFile>
{
    /// <inheritdoc />
    public async Task<Result<SupportAttachmentFile>> Handle(
        GetSupportAttachmentDownloadQuery query,
        CancellationToken ct)
    {
        var access = await unitOfWork.TicketQueryRepository.GetAttachmentAccessAsync(query.AttachmentId, ct);
        if (access is null)
            return TicketAttachmentErrors.NotFound(query.AttachmentId);

        var isOwner = query.UserId is { } uid && uid.Value == access.TicketOwnerId;
        if (!query.IsSupportStaff && !isOwner)
            return TicketAttachmentErrors.AccessDenied();

        var opened = await attachmentStorage.OpenAsync(access.StoragePath, ct);
        if (opened.IsFailure)
        {
            logger.LogWarning("Support attachment {AttachmentId} could not be opened from storage.", query.AttachmentId.Value);
            return Result<SupportAttachmentFile>.Failure(opened.Error);
        }

        return Result<SupportAttachmentFile>.Success(
            new SupportAttachmentFile(opened.Data!.Content, access.FileName, access.ContentType));
    }
}
