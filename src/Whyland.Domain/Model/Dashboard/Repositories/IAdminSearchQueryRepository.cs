using Whyland.Shared.Dtos.Admin.Search;

namespace Whyland.Domain.Model.Dashboard.Repositories;

/// <summary>
/// Dapper-backed read repository performing permission-scoped global keyword search across
/// permitted admin entities via <c>DapperFluentQueryBuilder</c>.
/// </summary>
public interface IAdminSearchQueryRepository
{
    /// <summary>
    /// Searches only the entity categories listed in <paramref name="allowedCategories"/> for
    /// matches against <paramref name="query"/> and returns up to <paramref name="limitPerCategory"/>
    /// records per category in a single batched database round-trip.
    /// </summary>
    /// <param name="query">Trimmed search keyword entered in the admin header.</param>
    /// <param name="allowedCategories">Set of permitted and user-enabled category keys.</param>
    /// <param name="limitPerCategory">Maximum matches to retrieve per entity category.</param>
    /// <param name="ct">A token to cancel the asynchronous query.</param>
    /// <returns>A grouped search result payload containing matching groups and counts.</returns>
    Task<AdminGlobalSearchResultDto> SearchAsync(
        string query,
        IReadOnlySet<string> allowedCategories,
        int limitPerCategory,
        CancellationToken ct = default);
}
