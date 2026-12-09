using Whyland.Domain.Model.Support.TicketDepartment.Errors;
using Whyland.Domain.Model.Support.TicketDepartment.Identifiers;
using Whyland.Shared.Results;
using TicketEntity = Whyland.Domain.Model.Support.Ticket.Entities.Ticket;
using TicketTopicEntity = Whyland.Domain.Model.Support.TicketTopic.Entities.TicketTopic;

namespace Whyland.Domain.Model.Support.TicketDepartment.Entities;

/// <summary>A support unit (Technical, Billing, Account, ...) that groups dynamic support topics and owns submitted tickets.</summary>
public class TicketDepartment : BaseEntity<TicketDepartmentId>, ISoftDeletable
{
    #region Limits

    /// <summary>Maximum allowed length of <see cref="Name"/>; also the database column size.</summary>
    public const int MaxNameLength = 100;

    /// <summary>Maximum allowed length of <see cref="Description"/>; also the database column size.</summary>
    public const int MaxDescriptionLength = 300;

    #endregion

    #region Properties

    /// <summary>Display name of the support department.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>Optional short hint shown under the department selector when creating a ticket.</summary>
    public string? Description { get; private set; }

    /// <summary>Inactive departments are hidden from new ticket creation and transfers, while keeping historical tickets valid.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Manual ordering weight in selectors and admin tables.</summary>
    public int DisplayOrder { get; private set; }

    /// <summary>The identifier of the user who performed the soft-delete operation.</summary>
    public UserId? DeletedBy { get; private set; }

    /// <summary>Indicates whether the row has been soft-deleted and must be excluded from ordinary queries.</summary>
    public bool IsDeleted { get; private set; }

    /// <summary>The UTC time at which the row was soft-deleted.</summary>
    public DateTime? DeletedAt { get; private set; }

    #endregion

    #region Relations

    /// <summary>Dynamic support topics defined under this department.</summary>
    public ICollection<TicketTopicEntity> Topics { get; } = [];

    /// <summary>Tickets currently assigned to this department.</summary>
    public ICollection<TicketEntity> Tickets { get; } = [];

    #endregion

    #region Construction

    /// <summary>Parameterless constructor required by ORMs. Create instances via <see cref="Create"/>.</summary>
    private TicketDepartment() { }

    /// <summary>Creates a new <see cref="TicketDepartment"/> after trimming and validating the fields.</summary>
    /// <param name="name">Display name of the department.</param>
    /// <param name="description">Optional short hint shown to customers.</param>
    /// <param name="isActive">Whether the department accepts new tickets.</param>
    /// <param name="displayOrder">Manual ordering weight; must be zero or greater.</param>
    /// <returns>The created department, or the first violated invariant.</returns>
    public static Result<TicketDepartment> Create(
        string name,
        string? description,
        bool isActive,
        int displayOrder)
    {
        var department = new TicketDepartment();
        var applied = department.Apply(name, description, isActive, displayOrder);
        return applied.IsFailure ? applied.Error : department;
    }

    #endregion

    #region Behaviour

    /// <summary>Updates the mutable properties of the department after trimming and validating the inputs.</summary>
    /// <param name="name">New display name.</param>
    /// <param name="description">New optional description.</param>
    /// <param name="isActive">Whether the department accepts new tickets.</param>
    /// <param name="displayOrder">Manual ordering weight; must be zero or greater.</param>
    /// <returns>Success when valid; otherwise the violated invariant leaving the entity unchanged.</returns>
    public Result Update(string name, string? description, bool isActive, int displayOrder) =>
        Apply(name, description, isActive, displayOrder);

    /// <summary>Moves the department to a new position during list reordering.</summary>
    /// <param name="displayOrder">Zero-based or one-based non-negative position.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="displayOrder"/> is negative.</exception>
    public void SetDisplayOrder(int displayOrder)
    {
        if (displayOrder < 0)
            throw new ArgumentOutOfRangeException(nameof(displayOrder), displayOrder, "Display order cannot be negative.");

        DisplayOrder = displayOrder;
    }

    /// <summary>Soft-deletes the department so the global query filter hides it.</summary>
    public void MarkDeleted()
    {
        IsDeleted = true;
        DeletedAt ??= DateTime.UtcNow;
    }

    /// <summary>Restores a soft-deleted department by clearing its deletion stamps.</summary>
    public void Restore()
    {
        IsDeleted = false;
        DeletedAt = null;
        DeletedBy = null;
    }

    private Result Apply(string name, string? description, bool isActive, int displayOrder)
    {
        var trimmedName = name?.Trim();
        var trimmedDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();

        if (string.IsNullOrWhiteSpace(trimmedName))
            return TicketDepartmentErrors.FieldRequired(nameof(Name));

        if (trimmedName.Length > MaxNameLength)
            return TicketDepartmentErrors.FieldTooLong(nameof(Name), MaxNameLength);

        if (trimmedDescription is not null && trimmedDescription.Length > MaxDescriptionLength)
            return TicketDepartmentErrors.FieldTooLong(nameof(Description), MaxDescriptionLength);

        if (displayOrder < 0)
            return TicketDepartmentErrors.GreaterThanOrEqualToZero(nameof(DisplayOrder));

        Name = trimmedName;
        Description = trimmedDescription;
        IsActive = isActive;
        DisplayOrder = displayOrder;

        return Result.Success();
    }

    #endregion
}
