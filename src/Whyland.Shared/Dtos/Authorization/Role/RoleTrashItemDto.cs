namespace Whyland.Shared.Dtos.Authorization.Role;

/// <summary>
/// One row of the role trash: the live listing columns plus the deletion stamp. The parameter order
/// mirrors the SQL select order; Dapper binds a positional record in that order.
/// </summary>
public sealed record RoleTrashItemDto(
    long Id,
    string Name,
    string Title,
    bool IsSystem,
    DateTime CreatedAt,
    DateTime? DeletedAt,
    long UserCount,
    long PermissionCount,
    string? CreatedByName,
    string? DeletedByName);
