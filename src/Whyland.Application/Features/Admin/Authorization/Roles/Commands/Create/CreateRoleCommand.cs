namespace Whyland.Application.Features.Admin.Authorization.Roles.Commands.Create;

/// <summary>Creates a custom role from the admin roles modal and returns its identifier.</summary>
/// <param name="Name">Unique role name, e.g. "ContentEditor".</param>
/// <param name="Title">Display title shown to operators, e.g. "ویرایشگر محتوا".</param>
public sealed record CreateRoleCommand(
    string Name,
    string Title) : ICommand<RoleId>;
