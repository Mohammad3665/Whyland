using Whyland.Shared.Filters;

namespace Whyland.Shared.Dtos.Blog.PublicBlog;

/// <summary>One published post as the public listing and the home page show it.</summary>
/// <param name="Id">Post identifier.</param>
/// <param name="Title">Post title.</param>
/// <param name="ShortDescription">The excerpt printed under the title.</param>
/// <param name="Slug">URL segment of the post.</param>
/// <param name="ImageUrl">Public URL of the cover, or null when none is stored.</param>
/// <param name="AuthorName">Display name of the author.</param>
/// <param name="CategoryName">Name of the post's category, or empty when it has none.</param>
/// <param name="CategorySlug">URL segment of the category, or empty.</param>
/// <param name="CreatedAt">The UTC time the post was written.</param>
public sealed record PublicBlogCardDto(
    long Id,
    string Title,
    string ShortDescription,
    string Slug,
    string? ImageUrl,
    string AuthorName,
    string CategoryName,
    string CategorySlug,
    DateTime CreatedAt);

/// <summary>One active blog category with how many published posts it holds.</summary>
/// <param name="Id">Category identifier.</param>
/// <param name="Name">Category name.</param>
/// <param name="Slug">URL segment of the category.</param>
/// <param name="PostCount">Number of published, non-deleted posts in the category.</param>
public sealed record PublicBlogCategoryDto(long Id, string Name, string Slug, int PostCount);

/// <summary>Everything the blog listing renders: the page of posts, the category sidebar and the recent posts.</summary>
/// <param name="Posts">The requested page of published posts.</param>
/// <param name="Categories">Categories that hold at least one published post.</param>
/// <param name="Recent">The newest posts, for the sidebar.</param>
public sealed record PublicBlogListDto(
    PagedResult<PublicBlogCardDto> Posts,
    IReadOnlyList<PublicBlogCategoryDto> Categories,
    IReadOnlyList<PublicBlogCardDto> Recent);

/// <summary>One published post in full, as its own page shows it.</summary>
/// <param name="Id">Post identifier.</param>
/// <param name="Title">Post title.</param>
/// <param name="ShortDescription">The excerpt shown under the title and in listings.</param>
/// <param name="Content">The article body, already sanitized when it was stored.</param>
/// <param name="Slug">URL segment of the post.</param>
/// <param name="ImageUrl">Public URL of the cover, or null when none is stored.</param>
/// <param name="AuthorName">Display name of the author.</param>
/// <param name="CategoryName">Name of the post's category, or empty when it has none.</param>
/// <param name="CategorySlug">URL segment of the category, or empty.</param>
/// <param name="CreatedAt">The UTC time the post was written.</param>
/// <param name="CommentCount">Number of live comments on the post.</param>
public sealed record PublicBlogPostDto(
    long Id,
    string Title,
    string ShortDescription,
    string Content,
    string Slug,
    string? ImageUrl,
    string AuthorName,
    string CategoryName,
    string CategorySlug,
    DateTime CreatedAt,
    int CommentCount);

/// <summary>The published posts written just before and just after one post.</summary>
/// <param name="Previous">The older post, or null when this is the oldest.</param>
/// <param name="Next">The newer post, or null when this is the newest.</param>
public sealed record PublicBlogNeighboursDto(PublicBlogCardDto? Previous, PublicBlogCardDto? Next);

/// <summary>What the single post page renders.</summary>
/// <param name="Post">The post itself.</param>
/// <param name="Neighbours">The older and newer posts around it.</param>
/// <param name="Categories">Categories that hold at least one published post.</param>
/// <param name="Recent">The newest posts, for the sidebar.</param>
public sealed record PublicBlogPageDto(
    PublicBlogPostDto Post,
    PublicBlogNeighboursDto Neighbours,
    IReadOnlyList<PublicBlogCategoryDto> Categories,
    IReadOnlyList<PublicBlogCardDto> Recent);
