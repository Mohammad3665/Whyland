using Whyland.Shared.Dtos.Admin.Search;

namespace Whyland.Application.Features.Admin.Search.Queries.GlobalSearch;

/// <summary>
/// Query executing a multi-entity admin header search across caller-permitted categories.
/// </summary>
/// <param name="Query">Raw search text entered by the signed-in staff user.</param>
/// <param name="AllowedCategories">Authorized and preference-enabled category keys from <see cref="AdminGlobalSearchCategoryKeys"/>.</param>
/// <param name="LimitPerCategory">Maximum records returned per category group (defaults to 5).</param>
public sealed record GetAdminGlobalSearchQuery(
    string Query,
    IReadOnlySet<string> AllowedCategories,
    int LimitPerCategory = 5) : IQuery<AdminGlobalSearchResultDto>;
