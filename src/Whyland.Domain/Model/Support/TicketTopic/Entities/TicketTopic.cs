using Whyland.Domain.Model.Support.Common.Enums;
using Whyland.Domain.Model.Support.TicketDepartment.Identifiers;
using Whyland.Domain.Model.Support.TicketTopic.Errors;
using Whyland.Domain.Model.Support.TicketTopic.Identifiers;
using Whyland.Shared.Results;
using TicketDepartmentEntity = Whyland.Domain.Model.Support.TicketDepartment.Entities.TicketDepartment;
using TicketEntity = Whyland.Domain.Model.Support.Ticket.Entities.Ticket;

namespace Whyland.Domain.Model.Support.TicketTopic.Entities;

/// <summary>A dynamic issue topic belonging to a <see cref="TicketDepartmentEntity"/>, carrying the admin-defined default <see cref="TicketPriority"/>.</summary>
public class TicketTopic : BaseEntity<TicketTopicId>, ISoftDeletable
{
    #region Limits

    /// <summary>Maximum allowed length of <see cref="Title"/>; also the database column size.</summary>
    public const int MaxTitleLength = 150;

    #endregion

    #region Properties

    /// <summary>The department that owns this topic.</summary>
    public TicketDepartmentId DepartmentId { get; private set; }

    /// <summary>Display title of the topic shown to customers and staff.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Default priority copied onto any ticket opened under this topic.</summary>
    public TicketPriority Priority { get; private set; }

    /// <summary>Inactive topics are hidden from new ticket creation and transfers, while keeping historical tickets valid.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Manual ordering weight within its department.</summary>
    public int DisplayOrder { get; private set; }

    /// <summary>The identifier of the user who performed the soft-delete operation.</summary>
    public UserId? DeletedBy { get; private set; }

    /// <summary>Indicates whether the row has been soft-deleted and must be excluded from ordinary queries.</summary>
    public bool IsDeleted { get; private set; }

    /// <summary>The UTC time at which the row was soft-deleted.</summary>
    public DateTime? DeletedAt { get; private set; }

    #endregion

    #region Relations

    /// <summary>The owning department.</summary>
    public TicketDepartmentEntity Department { get; private set; } = null!;

    /// <summary>Tickets classified under this topic.</summary>
    public ICollection<TicketEntity> Tickets { get; } = [];

    #endregion

    #region Construction

    /// <summary>Parameterless constructor required by ORMs. Create instances via <see cref="Create"/>.</summary>
    private TicketTopic() { }

    /// <summary>Creates a new <see cref="TicketTopic"/> under <paramref name="departmentId"/> with its default priority.</summary>
    /// <param name="departmentId">The owning department identifier.</param>
    /// <param name="title">Display title of the topic.</param>
    /// <param name="priority">Default priority assigned to tickets opened with this topic.</param>
    /// <param name="isActive">Whether the topic is available for new tickets and transfers.</param>
    /// <param name="displayOrder">Ordering weight within the department; must be zero or greater.</param>
    /// <returns>The created topic, or the first violated invariant.</returns>
    public static Result<TicketTopic> Create(
        TicketDepartmentId departmentId,
        string title,
        TicketPriority priority,
        bool isActive,
        int displayOrder)
    {
        if (departmentId == default)
            return TicketTopicErrors.FieldRequired(nameof(DepartmentId));

        var topic = new TicketTopic { DepartmentId = departmentId };
        var applied = topic.Apply(title, priority, isActive, displayOrder);
        return applied.IsFailure ? applied.Error : topic;
    }

    #endregion

    #region Behaviour

    /// <summary>Updates the mutable properties of the topic. Changing <paramref name="priority"/> applies to future tickets without altering existing snapshots.</summary>
    /// <param name="title">New display title.</param>
    /// <param name="priority">New default priority.</param>
    /// <param name="isActive">Whether the topic is available for selection.</param>
    /// <param name="displayOrder">Ordering weight within the department; must be zero or greater.</param>
    /// <returns>Success when valid; otherwise the violated invariant leaving the entity unchanged.</returns>
    public Result Update(string title, TicketPriority priority, bool isActive, int displayOrder) =>
        Apply(title, priority, isActive, displayOrder);

    /// <summary>Moves the topic to a new position during list reordering.</summary>
    /// <param name="displayOrder">Non-negative ordering weight.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="displayOrder"/> is negative.</exception>
    public void SetDisplayOrder(int displayOrder)
    {
        if (displayOrder < 0)
            throw new ArgumentOutOfRangeException(nameof(displayOrder), displayOrder, "Display order cannot be negative.");

        DisplayOrder = displayOrder;
    }

    /// <summary>Soft-deletes the topic so the global query filter hides it.</summary>
    public void MarkDeleted()
    {
        IsDeleted = true;
        DeletedAt ??= DateTime.UtcNow;
    }

    /// <summary>Restores a soft-deleted topic by clearing its deletion stamps.</summary>
    public void Restore()
    {
        IsDeleted = false;
        DeletedAt = null;
        DeletedBy = null;
    }

    private Result Apply(string title, TicketPriority priority, bool isActive, int displayOrder)
    {
        var trimmedTitle = title?.Trim();

        if (string.IsNullOrWhiteSpace(trimmedTitle))
            return TicketTopicErrors.FieldRequired(nameof(Title));

        if (trimmedTitle.Length > MaxTitleLength)
            return TicketTopicErrors.FieldTooLong(nameof(Title), MaxTitleLength);

        if (!Enum.IsDefined(priority))
            return TicketTopicErrors.InvalidPriority();

        if (displayOrder < 0)
            return TicketTopicErrors.GreaterThanOrEqualToZero(nameof(DisplayOrder));

        Title = trimmedTitle;
        Priority = priority;
        IsActive = isActive;
        DisplayOrder = displayOrder;

        return Result.Success();
    }

    #endregion
}
