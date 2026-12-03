using Whyland.Application.Common.Abstractions.UnitOfWork;
using Whyland.Shared.Dtos.Blog.PublicBlog;

namespace Whyland.Application.Features.Public.Blog.Queries.GetBlogList;

/// <summary>
/// Handles <see cref="GetBlogListQuery"/> by reading a page of published posts, the categories the
/// sidebar lists and the recent posts it shows.
/// </summary>
/// <remarks>A page past the end is answered with the last real page instead of an empty list.</remarks>
/// <param name="unitOfWork">Gives access to the public blog read repository.</param>
public sealed class GetBlogListQueryHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<GetBlogListQuery, PublicBlogListDto>
{
    /// <summary>Rows per page; six cards fill the template's layout.</summary>
    public const int PageSize = 6;

    /// <summary>How many posts the sidebar's «آخرین مقالات» shows.</summary>
    private const int RecentCount = 3;

    /// <summary>Reads the page and its sidebar.</summary>
    /// <param name="query">The requested page and filters.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The listing, or an error when the read fails.</returns>
    public async Task<Result<PublicBlogListDto>> Handle(GetBlogListQuery query, CancellationToken ct)
    {
        var repository = unitOfWork.PublicBlogQueryRepository;

        var page = query.Page < 1 ? 1 : query.Page;
        var search = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim();
        var categoryId = query.CategoryId is > 0 ? query.CategoryId : null;
        var sort = PublicBlogOptions.NormalizeSort(query.Sort);

        var posts = await repository.GetListAsync(page, PageSize, search, categoryId, sort, ct);

        if (posts.TotalPages > 0 && posts.Page > posts.TotalPages)
            posts = await repository.GetListAsync(posts.TotalPages, PageSize, search, categoryId, sort, ct);

        var categories = await repository.GetCategoriesAsync(ct);
        var recent = await repository.GetRecentAsync(RecentCount, ct);

        return new PublicBlogListDto(posts, categories, recent);
    }
}
