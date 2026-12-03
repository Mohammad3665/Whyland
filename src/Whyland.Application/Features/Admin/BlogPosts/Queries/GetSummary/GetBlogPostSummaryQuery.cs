using Whyland.Domain.Model.Blog.BlogPost.Identifiers;
using Whyland.Shared.Dtos.Blog.BlogPost;

namespace Whyland.Application.Features.Admin.BlogPosts.Queries.GetSummary;

/// <summary>Reads the title and slug of one live blog post for scoped admin sub-pages.</summary>
/// <param name="Id">Blog post identifier.</param>
public sealed record GetBlogPostSummaryQuery(BlogPostId Id) : IQuery<BlogPostSummaryDto>;
