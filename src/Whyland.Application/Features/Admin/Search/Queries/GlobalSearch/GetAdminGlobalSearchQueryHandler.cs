using Whyland.Shared.Dtos.Admin.Search;

namespace Whyland.Application.Features.Admin.Search.Queries.GlobalSearch;

/// <summary>
/// Handles <see cref="GetAdminGlobalSearchQuery"/> by validating minimum query length and
/// delegating batched multi-entity search to <see cref="IUnitOfWork.AdminSearchQueryRepository"/>.
/// </summary>
/// <param name="unitOfWork">Unit of work providing access to <see cref="IUnitOfWork.AdminSearchQueryRepository"/>.</param>
public sealed class GetAdminGlobalSearchQueryHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<GetAdminGlobalSearchQuery, AdminGlobalSearchResultDto>
{
    /// <summary>Minimum trimmed keyword length required before querying PostgreSQL.</summary>
    private const int MinQueryLength = 2;

    /// <summary>Hard upper cap on items per category to keep header dropdowns responsive.</summary>
    private const int MaxLimitPerCategory = 10;

    /// <summary>
    /// Executes the global admin search or returns an empty result when inputs do not qualify.
    /// </summary>
    /// <param name="query">Search parameters including keyword and permitted categories.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>Grouped search matches inside a successful <see cref="Result{TData}"/>.</returns>
    public async Task<Result<AdminGlobalSearchResultDto>> Handle(
        GetAdminGlobalSearchQuery query,
        CancellationToken ct)
    {
        var trimmed = (query.Query ?? string.Empty).Trim();

        if (trimmed.Length < MinQueryLength || query.AllowedCategories.Count == 0)
            return new AdminGlobalSearchResultDto(trimmed, 0, []);

        var cappedLimit = Math.Clamp(query.LimitPerCategory, 1, MaxLimitPerCategory);

        return await unitOfWork.AdminSearchQueryRepository.SearchAsync(
            trimmed,
            query.AllowedCategories,
            cappedLimit,
            ct);
    }
}
