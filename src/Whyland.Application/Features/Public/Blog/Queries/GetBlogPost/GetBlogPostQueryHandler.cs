using Whyland.Application.Common.Abstractions.UnitOfWork;
using Whyland.Shared.Dtos.Blog.PublicBlog;

namespace Whyland.Application.Features.Public.Blog.Queries.GetBlogPost;

/// <summary>
/// Handles <see cref="GetBlogPostQuery"/> by reading one published post, its older and newer
/// neighbours and the sidebar the page draws.
/// </summary>
/// <param name="unitOfWork">Gives access to the public blog read repository.</param>
public sealed class GetBlogPostQueryHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<GetBlogPostQuery, PublicBlogPageDto>
{
    /// <summary>How many posts the sidebar's «آخرین مقالات» shows.</summary>
    private const int RecentCount = 3;

    /// <summary>Reads the post and its page furniture.</summary>
    /// <param name="query">The requested slug.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The page, or a not-found failure when the post is not public.</returns>
    public async Task<Result<PublicBlogPageDto>> Handle(GetBlogPostQuery query, CancellationToken ct)
    {
        var repository = unitOfWork.PublicBlogQueryRepository;

        var post = await repository.GetBySlugAsync(query.Slug, ct);

        if (post is null)
            return BlogPostErrors.NotFoundBySlug(query.Slug);

        var neighbours = await repository.GetNeighboursAsync(post.CreatedAt, post.Id, ct);
        var categories = await repository.GetCategoriesAsync(ct);
        var recent = await repository.GetRecentAsync(RecentCount, ct);

        return new PublicBlogPageDto(post, neighbours, categories, recent);
    }
}
