namespace Whyland.Domain.Common.Primitives;

/// <summary>Marks entities that are soft-deleted instead of removed; the global query filter lives in the Infrastructure layer.</summary>
public interface ISoftDeletable
{
    /// <summary>Indicates whether the entity has been soft-deleted and must be excluded from ordinary queries.</summary>
    bool IsDeleted { get; }

    /// <summary>The UTC time at which the entity was soft-deleted.</summary>
    DateTime? DeletedAt { get; }

    /// <summary>The identifier of the user who performed the soft-delete operation.</summary>
    UserId? DeletedBy { get; }
}
