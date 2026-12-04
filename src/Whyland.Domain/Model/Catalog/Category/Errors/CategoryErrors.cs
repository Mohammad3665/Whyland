using Whyland.Domain.Common.Errors;

using CategoryEntity = Whyland.Domain.Model.Catalog.Category.Entities.Category;

namespace Whyland.Domain.Model.Catalog.Category.Errors;

/// <summary>Every failure the <see cref="CategoryEntity"/> aggregate can report, including the ones raised by the handlers that save or read it.</summary>
public static class CategoryErrors
{
    /// <summary>The specified field is required but was empty or whitespace.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <returns>The error for a required field that was left empty.</returns>
    public static DomainError FieldRequired(string field) =>
        DomainError.For<CategoryEntity>(nameof(FieldRequired), ErrorType.Validation, field: field);

    /// <summary>The specified field exceeds its maximum allowed length.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <param name="max">The maximum allowed length.</param>
    /// <returns>The error for a field that exceeds its length limit.</returns>
    public static DomainError FieldTooLong(string field, int max) =>
        DomainError.For<CategoryEntity>(nameof(FieldTooLong), ErrorType.Validation, field: field, ("Max", max));

    /// <summary>The specified field carries a negative value where only zero or above is allowed.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <returns>The error for a value below zero.</returns>
    public static DomainError GreaterThanOrEqualToZero(string field) =>
        DomainError.For<CategoryEntity>(nameof(GreaterThanOrEqualToZero), ErrorType.Validation, field: field);

    /// <summary>No category exists with the given identifier.</summary>
    /// <param name="id">The identifier that was looked up.</param>
    /// <returns>The not-found error for the entity.</returns>
    public static DomainError NotFound(CategoryId id) =>
        DomainError.For<CategoryEntity>(nameof(NotFound), ErrorType.NotFound, field: null, ("Id", id));

    /// <summary>The chosen parent does not exist: it was deleted, or it belongs to another aggregate.</summary>
    /// <param name="parentId">The parent identifier that could not be resolved.</param>
    /// <returns>The error for a parent that does not exist.</returns>
    public static DomainError ParentNotFound(CategoryId parentId) =>
        DomainError.For<CategoryEntity>(nameof(ParentNotFound), ErrorType.NotFound, field: null, ("ParentId", parentId));

    /// <summary>The name is already used by another category of the same sibling group, so the two would be indistinguishable where the catalogue is shown.</summary>
    /// <param name="name">The name that clashed.</param>
    /// <returns>The error for a name another row already uses.</returns>
    public static DomainError NameTaken(string name) =>
        DomainError.For<CategoryEntity>(nameof(NameTaken), ErrorType.Validation, nameof(CategoryEntity.Name), ("Name", name));

    /// <summary>The new parent is the category itself or one of its own descendants, which would make the tree un-walkable.</summary>
    /// <returns>The error for a parent that would create a cycle.</returns>
    public static DomainError CircularParent() =>
        DomainError.For<CategoryEntity>(nameof(CircularParent), ErrorType.Validation, nameof(CategoryEntity.ParentId));

    /// <summary>The move would push the branch past the depth the catalogue allows.</summary>
    /// <param name="maxDepth">The ceiling from the entity, so the message never hardcodes a number.</param>
    /// <returns>The error for a branch that would grow too deep.</returns>
    public static DomainError MaxDepthExceeded(int maxDepth) =>
        DomainError.For<CategoryEntity>(nameof(MaxDepthExceeded), ErrorType.Validation, nameof(CategoryEntity.ParentId), ("MaxDepth", maxDepth));

    /// <summary>The chosen parent already holds the largest number of children the catalogue allows, so there is no slot left under it — the branch is wide enough.</summary>
    /// <param name="max">The ceiling from the entity, so the message never hardcodes a number.</param>
    /// <returns>The error for a parent that already has too many children.</returns>
    public static DomainError MaxChildrenExceeded(int max) =>
        DomainError.For<CategoryEntity>(nameof(MaxChildrenExceeded), ErrorType.Validation, nameof(CategoryEntity.ParentId), ("Max", max));

    /// <summary>The category could not be created (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be created.</returns>
    public static DomainError CreateFailed() =>
        DomainError.For<CategoryEntity>(nameof(CreateFailed), ErrorType.Unexpected);

    /// <summary>The category could not be saved (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be updated.</returns>
    public static DomainError UpdateFailed() =>
        DomainError.For<CategoryEntity>(nameof(UpdateFailed), ErrorType.Unexpected);

    /// <summary>The category could not be soft-deleted (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be soft-deleted.</returns>
    public static DomainError SoftDeleteFailed() =>
        DomainError.For<CategoryEntity>(nameof(SoftDeleteFailed), ErrorType.Unexpected);

    /// <summary>The category could not be restored from the trash (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be restored.</returns>
    public static DomainError RestoreFailed() =>
        DomainError.For<CategoryEntity>(nameof(RestoreFailed), ErrorType.Unexpected);

    /// <summary>A live category of the same sibling group already holds the name this trashed row brings back, so restoring it would leave two indistinguishable rows in the same level.</summary>
    /// <param name="name">The name that clashed.</param>
    /// <returns>The error for a name the restore cannot reuse.</returns>
    public static DomainError RestoreNameTaken(string name) =>
        DomainError.For<CategoryEntity>(nameof(RestoreNameTaken), ErrorType.Validation, nameof(CategoryEntity.Name), ("Name", name));

    /// <summary>The category could not be hard-deleted: it is still referenced by another row (a course, for instance), so the database refused the delete.</summary>
    /// <returns>The error saying the record could not be purged.</returns>
    public static DomainError PurgeFailed() =>
        DomainError.For<CategoryEntity>(nameof(PurgeFailed), ErrorType.Validation);

    /// <summary>The categories could not be read (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the list could not be read.</returns>
    public static DomainError ListFailed() =>
        DomainError.For<CategoryEntity>(nameof(ListFailed), ErrorType.Unexpected);

    /// <summary>The category still has live children, so deleting it would leave a branch hanging on a parent that no longer exists.</summary>
    /// <param name="childCount">How many children are waiting above the category being deleted.</param>
    /// <returns>The error saying the row still has children.</returns>
    public static DomainError HasChildren(int childCount) =>
        DomainError.For<CategoryEntity>(nameof(HasChildren), ErrorType.Validation, field: null, ("ChildCount", childCount));

    /// <summary>The new display order could not be persisted (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the new order could not be saved.</returns>
    public static DomainError ReorderFailed() =>
        DomainError.For<CategoryEntity>(nameof(ReorderFailed), ErrorType.Unexpected);
}
