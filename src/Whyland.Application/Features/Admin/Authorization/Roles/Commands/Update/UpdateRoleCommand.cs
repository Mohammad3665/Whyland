namespace Whyland.Application.Features.Admin.Authorization.Roles.Commands.Update;

/// <summary>Renames an existing custom role and gives it a new display title.</summary>
/// <param name="Id">The identifier of the role to update.</param>
/// <param name="Name">The new unique role name.</param>
/// <param name="Title">The new display title.</param>
public sealed record UpdateRoleCommand(
    RoleId Id,
    string Name,
    string Title) : ICommand;
