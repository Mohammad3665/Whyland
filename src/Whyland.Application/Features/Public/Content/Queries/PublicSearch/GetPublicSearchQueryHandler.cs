using Whyland.Shared.Dtos.Public.Search;

namespace Whyland.Application.Features.Public.Content.Queries.PublicSearch;

/// <summary>
/// Handles <see cref="GetPublicSearchQuery"/> by validating minimum keyword length,
/// normalizing the search scope, and delegating to <see cref="IUnitOfWork.PublicSearchQueryRepository"/>.
/// </summary>
/// <remarks>
/// Short queries under <see cref="MinQueryLength"/> short-circuit immediately without issuing database round-trips.
/// </remarks>
/// <param name="unitOfWork">Unit of work exposing <see cref="IUnitOfWork.PublicSearchQueryRepository"/>.</param>
public sealed class GetPublicSearchQueryHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<GetPublicSearchQuery, PublicSearchResultDto>
{
    #region Constants

    /// <summary>Minimum trimmed keyword length required before executing PostgreSQL search queries.</summary>
    private const int MinQueryLength = 2;

    /// <summary>Hard upper limit on suggestions returned per content category.</summary>
    private const int MaxLimitPerType = 8;

    #endregion

    #region Handling

    /// <summary>
    /// Validates query inputs and fetches matching published suggestions from the search repository.
    /// </summary>
    /// <param name="query">Incoming public autocomplete search request.</param>
    /// <param name="ct">A token to cancel the asynchronous query.</param>
    /// <returns>Grouped autocomplete matches wrapped in a successful <see cref="Result{TData}"/>.</returns>
    public async Task<Result<PublicSearchResultDto>> Handle(
        GetPublicSearchQuery query,
        CancellationToken ct)
    {
        var trimmed = (query.Query ?? string.Empty).Trim();
        if (trimmed.Length < MinQueryLength)
            return new PublicSearchResultDto(trimmed, [], []);

        var scope = NormalizeScope(query.Scope);
        var cappedLimit = Math.Clamp(query.LimitPerType, 1, MaxLimitPerType);

        return await unitOfWork.PublicSearchQueryRepository.SearchAsync(
            trimmed,
            scope,
            cappedLimit,
            ct);
    }

    #endregion

    #region Helpers

    /// <summary>
    /// Normalizes arbitrary scope text into one of the canonical values declared on <see cref="PublicSearchScopes"/>.
    /// </summary>
    /// <param name="rawScope">Requested scope value from query string or caller.</param>
    /// <returns>Canonical lowercase scope key defaulting to <see cref="PublicSearchScopes.All"/>.</returns>
    private static string NormalizeScope(string? rawScope) =>
        rawScope?.Trim().ToLowerInvariant() switch
        {
            PublicSearchScopes.Courses => PublicSearchScopes.Courses,
            PublicSearchScopes.Blogs => PublicSearchScopes.Blogs,
            _ => PublicSearchScopes.All
        };

    #endregion
}
