using Whyland.Shared.Dtos.Blog.PublicBlog;

namespace Whyland.Application.Features.Public.Blog.Queries.GetBlogList;

/// <summary>Reads one page of the public blog listing.</summary>
/// <param name="Page">One-based page number; out-of-range numbers settle on the last real page.</param>
/// <param name="Search">Text matched against the title, the excerpt and the body.</param>
/// <param name="CategoryId">Category selected in the sidebar, when any.</param>
/// <param name="Sort">Sort key: <c>newest</c>, <c>popular</c> or <c>oldest</c>.</param>
public sealed record GetBlogListQuery(
    int Page = 1,
    string? Search = null,
    long? CategoryId = null,
    string? Sort = null) : IQuery<PublicBlogListDto>;
