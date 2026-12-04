namespace Whyland.Application.Features.Admin.Authorization.Roles.Commands.Delete;

/// <summary>Soft-deletes an existing custom role by its identifier.</summary>
/// <param name="Id">The identifier of the role to soft-delete.</param>
public sealed record DeleteRoleCommand(RoleId Id) : ICommand;
