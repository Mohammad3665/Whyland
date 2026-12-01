using Whyland.Shared.Dtos.Blog.PublicBlog;

namespace Whyland.Application.Features.Public.Blog.Queries.GetBlogPost;

/// <summary>Reads one published blog post and the posts written around it.</summary>
/// <param name="Slug">The URL segment of the post.</param>
public sealed record GetBlogPostQuery(string Slug) : IQuery<PublicBlogPageDto>;
