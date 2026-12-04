using Whyland.Domain.Model.Blog.BlogPost.Errors;
using Whyland.Shared.Dtos.Blog.BlogPost;

namespace Whyland.Application.Features.Admin.BlogPosts.Queries.GetSummary;

/// <summary>Handles <see cref="GetBlogPostSummaryQuery"/> through the blog post read repository.</summary>
/// <param name="unitOfWork">Provides access to the blog post query repository.</param>
public sealed class GetBlogPostSummaryQueryHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<GetBlogPostSummaryQuery, BlogPostSummaryDto>
{
    /// <summary>Resolves the post summary or returns <see cref="BlogPostErrors.NotFound"/>.</summary>
    /// <param name="query">The post identifier query.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result holding the blog post summary, or the reason the operation failed.</returns>
    public async Task<Result<BlogPostSummaryDto>> Handle(
        GetBlogPostSummaryQuery query,
        CancellationToken ct)
    {
        var summary = await unitOfWork.BlogPostQueryRepository.GetSummaryByIdAsync(query.Id, ct);
        return summary is null ? BlogPostErrors.NotFound(query.Id) : summary;
    }
}
