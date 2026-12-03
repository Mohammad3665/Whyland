namespace Whyland.Application.Features.Public.Interactions.Comments.Commands.CreateBlogComment;

/// <summary>
/// Writes a comment on a published blog post, optionally as a reply to another comment of the same
/// article.
/// </summary>
/// <param name="BlogPostId">The blog post being commented on.</param>
/// <param name="AuthorId">The signed-in account writing the comment.</param>
/// <param name="Body">The comment text.</param>
/// <param name="ParentId">The comment being answered, or null for a root comment.</param>
public sealed record CreateBlogCommentCommand(
    long BlogPostId,
    Guid AuthorId,
    string Body,
    long? ParentId = null) : ICommand<long>;
