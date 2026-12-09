using Whyland.Domain.Model.Support.Ticket.ValueObjects;

namespace Whyland.Application.Features.Support;

/// <summary>Saves batches of support ticket attachments to protected storage and cleans up any written files if validation or database persistence subsequently fails.</summary>
public sealed class TicketAttachmentBatchStore(
    ITicketAttachmentStorageService storage,
    IOptions<SupportOptions> options,
    ILogger<TicketAttachmentBatchStore> logger)
{
    private readonly SupportOptions _options = options.Value;

    /// <summary>Validates the attachment count, writes every file to protected storage, and rolls back written files on the first failure.</summary>
    /// <param name="uploads">Optional uploaded files.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Domain-ready attachment descriptors, or the failure error.</returns>
    public async Task<Result<IReadOnlyList<NewTicketAttachment>>> SaveBatchAsync(
        IReadOnlyList<TicketAttachmentUpload>? uploads,
        CancellationToken ct = default)
    {
        if (uploads is null || uploads.Count == 0)
            return Result<IReadOnlyList<NewTicketAttachment>>.Success([]);

        var maxAllowed = Math.Min(TicketMessage.MaxAttachments, Math.Max(1, _options.MaxAttachmentsPerMessage));
        if (uploads.Count > maxAllowed)
            return TicketMessageErrors.TooManyAttachments(maxAllowed);

        var saved = new List<NewTicketAttachment>(uploads.Count);

        foreach (var upload in uploads)
        {
            var storedResult = await storage.SaveAsync(
                upload.Content,
                upload.FileName,
                upload.ContentType,
                upload.Length,
                ct);

            if (storedResult.IsFailure)
            {
                await RollbackAsync(saved, ct);
                return Result<IReadOnlyList<NewTicketAttachment>>.Failure(storedResult.Error);
            }

            var stored = storedResult.Data!;
            var displayName = storage.SanitizeFileName(upload.FileName);
            if (string.IsNullOrWhiteSpace(displayName))
                displayName = $"attachment{Path.GetExtension(stored.RelativePath)}";

            saved.Add(new NewTicketAttachment(
                displayName,
                stored.RelativePath,
                stored.ContentType,
                stored.SizeBytes));
        }

        return Result<IReadOnlyList<NewTicketAttachment>>.Success(saved);
    }

    /// <summary>Deletes every file in <paramref name="saved"/> quietly after a failed domain check or failed transaction.</summary>
    /// <param name="saved">Files written during the current command.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task RollbackAsync(IEnumerable<NewTicketAttachment> saved, CancellationToken ct = default)
    {
        foreach (var file in saved)
        {
            var deleted = await storage.DeleteAsync(file.StoragePath, ct);
            if (deleted.IsFailure)
                logger.LogWarning("Orphaned support attachment {StoragePath} could not be removed.", file.StoragePath);
        }
    }
}
