namespace Whyland.Shared.Dtos.Blog.BlogPost;

/// <summary>
/// Minimal identifying metadata for one blog post, used by scoped admin sub-pages such as blog
/// comment moderation.
/// </summary>
/// <param name="Id">Blog post identifier.</param>
/// <param name="Title">Article title shown in the sub-page header.</param>
/// <param name="Slug">Public URL segment of the post.</param>
public sealed record BlogPostSummaryDto(long Id, string Title, string Slug);
