using Whyland.Domain.Model.Support.Ticket.Identifiers;
using Whyland.Domain.Model.Support.Ticket.ValueObjects;
using Whyland.Domain.Model.Support.TicketMessage.Enums;
using Whyland.Domain.Model.Support.TicketMessage.Errors;
using Whyland.Domain.Model.Support.TicketMessage.Identifiers;
using Whyland.Shared.Results;
using TicketAttachmentEntity = Whyland.Domain.Model.Support.TicketAttachment.Entities.TicketAttachment;
using TicketEntity = Whyland.Domain.Model.Support.Ticket.Entities.Ticket;

namespace Whyland.Domain.Model.Support.TicketMessage.Entities;

/// <summary>An immutable entry in a <see cref="TicketEntity"/> conversation thread: either a customer/staff reply or a system timeline notice.</summary>
public class TicketMessage : BaseEntity<TicketMessageId>
{
    #region Limits

    /// <summary>Maximum allowed length of <see cref="Body"/>; also the database column size.</summary>
    public const int MaxBodyLength = 4000;

    /// <summary>Maximum number of file attachments allowed on a single reply message.</summary>
    public const int MaxAttachments = 3;

    #endregion

    private readonly List<TicketAttachmentEntity> _attachments = [];

    #region Properties

    /// <summary>The ticket aggregate that owns this message.</summary>
    public TicketId TicketId { get; private set; }

    /// <summary>The user who wrote the reply, or the staff member who triggered the system event.</summary>
    public UserId AuthorId { get; private set; }

    /// <summary>Whether this entry is a normal conversation reply or a system timeline notice.</summary>
    public TicketMessageType Type { get; private set; }

    /// <summary>True for staff replies and system notices; in customer views, staff identities are masked behind the support team label.</summary>
    public bool IsStaff { get; private set; }

    /// <summary>Required plain-text body of the message or system event.</summary>
    public string Body { get; private set; } = string.Empty;

    /// <summary>Protected file attachments uploaded with this message (always empty for system messages).</summary>
    public IReadOnlyCollection<TicketAttachmentEntity> Attachments => _attachments;

    #endregion

    #region Relations

    /// <summary>The owning ticket aggregate.</summary>
    public TicketEntity Ticket { get; private set; } = null!;

    /// <summary>The author account.</summary>
    public User Author { get; private set; } = null!;

    #endregion

    #region Construction

    /// <summary>Parameterless constructor required by ORMs.</summary>
    private TicketMessage() { }

    /// <summary>Creates a conversation reply message inside a <see cref="TicketEntity"/>.</summary>
    /// <param name="ticketId">The owning ticket identifier.</param>
    /// <param name="authorId">The account writing the reply.</param>
    /// <param name="isStaff">Whether the reply is sent on behalf of support staff.</param>
    /// <param name="body">Required plain-text body.</param>
    /// <param name="attachments">Optional validated attachments (at most <see cref="MaxAttachments"/>).</param>
    /// <returns>The created message, or the first violated invariant.</returns>
    internal static Result<TicketMessage> CreateReply(
        TicketId ticketId,
        UserId authorId,
        bool isStaff,
        string body,
        IReadOnlyList<NewTicketAttachment>? attachments)
    {
        if (authorId == default)
            return TicketMessageErrors.FieldRequired(nameof(AuthorId));

        var trimmedBody = body?.Trim();
        if (string.IsNullOrWhiteSpace(trimmedBody))
            return TicketMessageErrors.FieldRequired(nameof(Body));

        if (trimmedBody.Length > MaxBodyLength)
            return TicketMessageErrors.FieldTooLong(nameof(Body), MaxBodyLength);

        if (attachments is { Count: > MaxAttachments })
            return TicketMessageErrors.TooManyAttachments(MaxAttachments);

        var message = new TicketMessage
        {
            TicketId = ticketId,
            AuthorId = authorId,
            Type = TicketMessageType.Reply,
            IsStaff = isStaff,
            Body = trimmedBody,
        };

        if (attachments is { Count: > 0 })
        {
            foreach (var item in attachments)
            {
                var createdAttachment = TicketAttachmentEntity.Create(
                    item.FileName,
                    item.StoragePath,
                    item.ContentType,
                    item.Size);

                if (createdAttachment.IsFailure)
                    return createdAttachment.Error;

                message._attachments.Add(createdAttachment.Data!);
            }
        }

        return message;
    }

    /// <summary>Creates a system timeline notice (such as a department transfer) without attachments.</summary>
    /// <param name="ticketId">The owning ticket identifier.</param>
    /// <param name="actorId">The staff member who performed the action.</param>
    /// <param name="body">Localized plain-text description of the system event.</param>
    /// <returns>The created system message, or the first violated invariant.</returns>
    internal static Result<TicketMessage> CreateSystem(
        TicketId ticketId,
        UserId actorId,
        string body)
    {
        if (actorId == default)
            return TicketMessageErrors.FieldRequired(nameof(AuthorId));

        var trimmedBody = body?.Trim();
        if (string.IsNullOrWhiteSpace(trimmedBody))
            return TicketMessageErrors.FieldRequired(nameof(Body));

        if (trimmedBody.Length > MaxBodyLength)
            return TicketMessageErrors.FieldTooLong(nameof(Body), MaxBodyLength);

        return new TicketMessage
        {
            TicketId = ticketId,
            AuthorId = actorId,
            Type = TicketMessageType.System,
            IsStaff = true,
            Body = trimmedBody,
        };
    }

    #endregion
}
