using Whyland.Domain.Model.Support.TicketAttachment.Errors;
using Whyland.Domain.Model.Support.TicketAttachment.Identifiers;
using Whyland.Domain.Model.Support.TicketMessage.Identifiers;
using Whyland.Shared.Results;
using TicketMessageEntity = Whyland.Domain.Model.Support.TicketMessage.Entities.TicketMessage;

namespace Whyland.Domain.Model.Support.TicketAttachment.Entities;

/// <summary>A protected file attached to a <see cref="TicketMessageEntity"/>. Metadata is persisted in PostgreSQL while the binary lives under protected local storage.</summary>
public class TicketAttachment : BaseEntity<TicketAttachmentId>
{
    #region Limits

    /// <summary>Maximum allowed length of <see cref="FileName"/>; also the database column size.</summary>
    public const int MaxFileNameLength = 256;

    /// <summary>Maximum allowed length of <see cref="StoragePath"/>; also the database column size.</summary>
    public const int MaxStoragePathLength = 512;

    /// <summary>Maximum allowed length of <see cref="ContentType"/>; also the database column size.</summary>
    public const int MaxContentTypeLength = 128;

    #endregion

    #region Properties

    /// <summary>The message that owns this attachment.</summary>
    public TicketMessageId MessageId { get; private set; }

    /// <summary>Sanitized display/download file name shown in the thread.</summary>
    public string FileName { get; private set; } = string.Empty;

    /// <summary>Server-generated protected storage key; never a physical path or public URL.</summary>
    public string StoragePath { get; private set; } = string.Empty;

    /// <summary>Verified MIME content type resolved from the uploaded file signature.</summary>
    public string ContentType { get; private set; } = string.Empty;

    /// <summary>Stored file size in bytes.</summary>
    public long Size { get; private set; }

    #endregion

    #region Relations

    /// <summary>The owning ticket message.</summary>
    public TicketMessageEntity Message { get; private set; } = null!;

    #endregion

    #region Construction

    /// <summary>Parameterless constructor required by ORMs.</summary>
    private TicketAttachment() { }

    /// <summary>Creates a validated attachment inside a <see cref="TicketMessageEntity"/>.</summary>
    /// <param name="fileName">Sanitized display name.</param>
    /// <param name="storagePath">Server-generated protected storage key.</param>
    /// <param name="contentType">Verified MIME content type.</param>
    /// <param name="size">File size in bytes.</param>
    /// <returns>The created attachment, or the first violated invariant.</returns>
    internal static Result<TicketAttachment> Create(
        string fileName,
        string storagePath,
        string contentType,
        long size)
    {
        var trimmedName = fileName?.Trim();
        var trimmedPath = storagePath?.Trim();
        var trimmedType = contentType?.Trim();

        if (string.IsNullOrWhiteSpace(trimmedName))
            return TicketAttachmentErrors.FieldRequired(nameof(FileName));

        if (trimmedName.Length > MaxFileNameLength)
            return TicketAttachmentErrors.FieldTooLong(nameof(FileName), MaxFileNameLength);

        if (string.IsNullOrWhiteSpace(trimmedPath))
            return TicketAttachmentErrors.FieldRequired(nameof(StoragePath));

        if (trimmedPath.Length > MaxStoragePathLength)
            return TicketAttachmentErrors.FieldTooLong(nameof(StoragePath), MaxStoragePathLength);

        if (string.IsNullOrWhiteSpace(trimmedType))
            return TicketAttachmentErrors.FieldRequired(nameof(ContentType));

        if (trimmedType.Length > MaxContentTypeLength)
            return TicketAttachmentErrors.FieldTooLong(nameof(ContentType), MaxContentTypeLength);

        if (size <= 0)
            return TicketAttachmentErrors.InvalidSize();

        return new TicketAttachment
        {
            FileName = trimmedName,
            StoragePath = trimmedPath,
            ContentType = trimmedType,
            Size = size,
        };
    }

    #endregion
}
