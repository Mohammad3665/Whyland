using Whyland.Application.Common.Abstractions.Caching;
using Whyland.Shared.Dtos.Settings;

namespace Whyland.Application.Features.Settings.Queries.GetFooterCategories;

/// <summary>
/// Query returning active root-level course categories (<c>ParentId == null</c>) for the public footer.
/// </summary>
/// <remarks>
/// Results are cached under <c>Category</c> so every category write command (<c>Create</c>, <c>Update</c>,
/// <c>Delete</c>, <c>Restore</c>, <c>Purge</c>, <c>Reorder</c>) invalidates the footer list immediately.
/// </remarks>
public sealed record GetFooterCategoriesQuery : IQuery<IReadOnlyList<FooterCategoryLinkDto>>;

/// <summary>
/// Handles <see cref="GetFooterCategoriesQuery"/> by reading active root categories via cache and Dapper.
/// </summary>
/// <param name="unitOfWork">Unit of work exposing <c>SiteSettingQueryRepository</c>.</param>
/// <param name="cache">Application cache storing the root category navigation items.</param>
public sealed class GetFooterCategoriesQueryHandler(
    IUnitOfWork unitOfWork,
    ICacheService cache) : IQueryHandler<GetFooterCategoriesQuery, IReadOnlyList<FooterCategoryLinkDto>>
{
    /// <summary>Cache list scope identifying active top-level footer categories.</summary>
    private const string CacheScope = "footer-roots";

    /// <summary>
    /// Reads cached active root categories or loads them from PostgreSQL on a cache miss.
    /// </summary>
    /// <param name="query">The footer category query instance.</param>
    /// <param name="ct">A token to cancel the cache or database operation.</param>
    /// <returns>Ordered list of active top-level categories for <c>/courses?category={Id}</c> links.</returns>
    public async Task<Result<IReadOnlyList<FooterCategoryLinkDto>>> Handle(
        GetFooterCategoriesQuery query,
        CancellationToken ct)
    {
        var items = await cache.GetOrSetAsync(
            CacheKeys.List<Category>(CacheScope),
            token => unitOfWork.SiteSettingQueryRepository.GetFooterCategoriesAsync(token),
            cancellationToken: ct);

        return Result<IReadOnlyList<FooterCategoryLinkDto>>.Success(items);
    }
}
