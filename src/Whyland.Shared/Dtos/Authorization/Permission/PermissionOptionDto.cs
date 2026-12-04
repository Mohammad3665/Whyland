namespace Whyland.Shared.Dtos.Authorization.Permission;

/// <summary>One entry of the permission catalogue the role editor renders its tree from.</summary>
/// <param name="Id">The permission identifier the grant is written with.</param>
/// <param name="Key">The dotted key evaluated by the authorization handler (e.g. "Users.Create").</param>
/// <param name="Name">The display name of the permission.</param>
public sealed record PermissionOptionDto(
    long Id,
    string Key,
    string Name);
