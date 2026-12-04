namespace Whyland.Application.Features.Admin.Authorization.Roles.Commands.SavePermissions;

/// <summary>Makes a custom role's permission set exactly the identifiers submitted by the roles editor.</summary>
/// <param name="RoleId">The role whose grants are rewritten.</param>
/// <param name="PermissionIds">Every permission the role should end up holding.</param>
public sealed record SaveRolePermissionsCommand(
    RoleId RoleId,
    List<PermissionId> PermissionIds) : ICommand;
