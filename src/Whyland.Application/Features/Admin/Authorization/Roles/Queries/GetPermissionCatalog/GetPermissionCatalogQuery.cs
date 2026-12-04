using Whyland.Shared.Dtos.Authorization.Permission;

namespace Whyland.Application.Features.Admin.Authorization.Roles.Queries.GetPermissionCatalog;

/// <summary>Reads the live permission catalogue that the roles editor builds its tree from.</summary>
public sealed record GetPermissionCatalogQuery : IQuery<IReadOnlyList<PermissionOptionDto>>;
