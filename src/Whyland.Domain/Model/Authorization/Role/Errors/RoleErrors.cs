using Whyland.Domain.Common.Errors;

using RoleEntity = Whyland.Domain.Model.Authorization.Role.Entities.Role;

namespace Whyland.Domain.Model.Authorization.Role.Errors;

/// <summary>Every failure the <see cref="RoleEntity"/> aggregate can report, including the ones raised by the handlers that save or read it.</summary>
public static class RoleErrors
{
    /// <summary>The specified field is required but was empty or whitespace.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <returns>The error for a required field that was left empty.</returns>
    public static DomainError FieldRequired(string field) =>
        DomainError.For<RoleEntity>(nameof(FieldRequired), ErrorType.Validation, field: field);

    /// <summary>The specified field exceeds its maximum allowed length.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <param name="max">The maximum allowed length.</param>
    /// <returns>The error for a field that exceeds its length limit.</returns>
    public static DomainError FieldTooLong(string field, int max) =>
        DomainError.For<RoleEntity>(nameof(FieldTooLong), ErrorType.Validation, field: field, ("Max", max));

    /// <summary>No role exists with the given identifier.</summary>
    /// <param name="id">The identifier that was looked up.</param>
    /// <returns>The not-found error for the entity.</returns>
    public static DomainError NotFound(RoleId id) =>
        DomainError.For<RoleEntity>(nameof(NotFound), ErrorType.NotFound, field: null, ("Id", id));

    /// <summary>The name is already used by another role.</summary>
    /// <param name="name">The name that clashed.</param>
    /// <returns>The error for a name another row already uses.</returns>
    public static DomainError NameTaken(string name) =>
        DomainError.For<RoleEntity>(nameof(NameTaken), ErrorType.Validation, nameof(RoleEntity.Name), ("Name", name));

    /// <summary>A role the application itself depends on (the seeder's SuperAdmin/Admin/Instructor/User) was asked to be renamed, retitled or deleted.</summary>
    /// <returns>The error for changing a built-in role.</returns>
    public static DomainError SystemRoleProtected() =>
        DomainError.For<RoleEntity>(nameof(SystemRoleProtected), ErrorType.Validation);

    /// <summary>One of the permission identifiers of a grant does not exist, so the role would be given a key nothing can ever honour.</summary>
    /// <param name="permissionId">The identifier that could not be resolved.</param>
    /// <returns>The error for a permission that does not exist.</returns>
    public static DomainError PermissionNotFound(PermissionId permissionId) =>
        DomainError.For<RoleEntity>(nameof(PermissionNotFound), ErrorType.NotFound, field: null, ("PermissionId", permissionId));

    /// <summary>The role could not be created (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be created.</returns>
    public static DomainError CreateFailed() =>
        DomainError.For<RoleEntity>(nameof(CreateFailed), ErrorType.Unexpected);

    /// <summary>The role could not be updated (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be updated.</returns>
    public static DomainError UpdateFailed() =>
        DomainError.For<RoleEntity>(nameof(UpdateFailed), ErrorType.Unexpected);

    /// <summary>The role could not be deleted (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be soft-deleted.</returns>
    public static DomainError SoftDeleteFailed() =>
        DomainError.For<RoleEntity>(nameof(SoftDeleteFailed), ErrorType.Unexpected);

    /// <summary>The role could not be restored from the trash (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be restored.</returns>
    public static DomainError RestoreFailed() =>
        DomainError.For<RoleEntity>(nameof(RestoreFailed), ErrorType.Unexpected);

    /// <summary>A live role already holds the name this trashed row brings back.</summary>
    /// <param name="name">The name that clashed.</param>
    /// <returns>The error for a name the restore cannot reuse.</returns>
    public static DomainError RestoreNameTaken(string name) =>
        DomainError.For<RoleEntity>(nameof(RestoreNameTaken), ErrorType.Validation, nameof(RoleEntity.Name), ("Name", name));

    /// <summary>The role could not be hard-deleted (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be purged.</returns>
    public static DomainError PurgeFailed() =>
        DomainError.For<RoleEntity>(nameof(PurgeFailed), ErrorType.Validation);

    /// <summary>The trash list could not be read; masked behind a generic message.</summary>
    /// <returns>The error saying the trash list could not be read.</returns>
    public static DomainError TrashListFailed() =>
        DomainError.For<RoleEntity>(nameof(TrashListFailed), ErrorType.Unexpected);

    /// <summary>The role list could not be read; masked behind a generic message.</summary>
    /// <returns>The error saying the list could not be read.</returns>
    public static DomainError ListFailed() =>
        DomainError.For<RoleEntity>(nameof(ListFailed), ErrorType.Unexpected);
}
