using Whyland.Shared.Dtos.Public.Search;

namespace Whyland.Domain.Model.Content.Search.Repositories;

/// <summary>
/// Dapper-backed read repository supplying live autocomplete suggestions over published courses
/// and published blog articles for the public storefront.
/// </summary>
/// <remarks>
/// Implementations must strictly restrict output to published, non-deleted entities and use
/// parameterized fluent query builders without leaking draft or archived items.
/// </remarks>
public interface IPublicSearchQueryRepository
{
    /// <summary>
    /// Searches published courses and/or published blog articles matching <paramref name="query"/>
    /// inside a single batched database round-trip.
    /// </summary>
    /// <param name="query">Trimmed keyword entered by the visitor.</param>
    /// <param name="scope">Scope filter from <c>PublicSearchScopes</c> (<c>all</c>, <c>courses</c>, or <c>blogs</c>).</param>
    /// <param name="limitPerType">Maximum number of suggestions returned per content type.</param>
    /// <param name="ct">A token to cancel the asynchronous query.</param>
    /// <returns>Matching published course and article suggestions.</returns>
    Task<PublicSearchResultDto> SearchAsync(
        string query,
        string scope,
        int limitPerType,
        CancellationToken ct = default);
}
