namespace Whyland.Shared.Dtos.Interactions.Comment;

/// <summary>
/// One comment as the public page renders it, with everything the author line needs.
/// </summary>
/// <param name="Id">Comment identifier.</param>
/// <param name="ParentId">The comment this one answers, or null for a root comment.</param>
/// <param name="Body">The comment text.</param>
/// <param name="AuthorId">The account that wrote it.</param>
/// <param name="AuthorName">Full name of the author.</param>
/// <param name="AuthorAvatarPath">Stored path or URL of the author's avatar, or null when there is none.</param>
/// <param name="ReplyToAuthorName">Name of the author being answered, or null for a root comment.</param>
/// <param name="CreatedAt">UTC time the comment was written.</param>
public sealed record PublicCommentDto(
    long Id,
    long? ParentId,
    string Body,
    Guid AuthorId,
    string AuthorName,
    string? AuthorAvatarPath,
    string? ReplyToAuthorName,
    DateTime CreatedAt);

/// <summary>
/// One comment of a public thread, already placed under the comment it answers.
/// </summary>
/// <param name="Id">Comment identifier.</param>
/// <param name="ParentId">The comment this one answers, or null for a root comment.</param>
/// <param name="Depth">Nesting level; 1 for a root comment, 2 for its replies.</param>
/// <param name="Body">The comment text.</param>
/// <param name="AuthorId">The account that wrote it.</param>
/// <param name="AuthorName">Full name of the author.</param>
/// <param name="AuthorAvatarUrl">Public URL of the author's avatar, or null to show the initial letter.</param>
/// <param name="ReplyToAuthorName">Name of the author being answered, or null.</param>
/// <param name="CreatedAt">UTC time the comment was written.</param>
/// <param name="CanDelete">Whether the viewer wrote this comment and may remove it.</param>
public sealed record PublicCommentThreadItemDto(
    long Id,
    long? ParentId,
    int Depth,
    string Body,
    Guid AuthorId,
    string AuthorName,
    string? AuthorAvatarUrl,
    string? ReplyToAuthorName,
    DateTime CreatedAt,
    bool CanDelete);

/// <summary>
/// One row of the admin comment list. The excerpt is clamped client-side; the target is either a
/// course or a blog post, with the slug the public page links to.
/// </summary>
/// <param name="Id">Comment identifier.</param>
/// <param name="Body">The full comment text.</param>
/// <param name="ParentId">Identifier of the parent comment when this is a reply, or null for a root comment.</param>
/// <param name="CourseId">Course identifier when the comment is on a course.</param>
/// <param name="CourseName">Course name when the comment is on a course.</param>
/// <param name="CourseSlug">Course URL segment when the comment is on a course.</param>
/// <param name="BlogPostId">Blog post identifier when the comment is on an article.</param>
/// <param name="BlogPostTitle">Blog post title when the comment is on an article.</param>
/// <param name="BlogPostSlug">Blog post URL segment when the comment is on an article.</param>
/// <param name="AuthorName">Full name of the author.</param>
/// <param name="CreatedAt">UTC time the comment was written.</param>
public sealed record CommentListItemDto(
    long Id,
    string Body,
    long? ParentId,
    long? CourseId,
    string? CourseName,
    string? CourseSlug,
    long? BlogPostId,
    string? BlogPostTitle,
    string? BlogPostSlug,
    string AuthorName,
    DateTime CreatedAt);

/// <summary>
/// One comment in full, as the admin details modal shows it.
/// </summary>
/// <param name="Id">Comment identifier.</param>
/// <param name="Body">The full comment text.</param>
/// <param name="CourseId">Course identifier when the comment is on a course.</param>
/// <param name="CourseName">Course name when the comment is on a course.</param>
/// <param name="CourseSlug">Course URL segment when the comment is on a course.</param>
/// <param name="BlogPostId">Blog post identifier when the comment is on an article.</param>
/// <param name="BlogPostTitle">Blog post title when the comment is on an article.</param>
/// <param name="BlogPostSlug">Blog post URL segment when the comment is on an article.</param>
/// <param name="ParentId">The comment this one answers, or null.</param>
/// <param name="AuthorId">The account that wrote it.</param>
/// <param name="AuthorName">Full name of the author.</param>
/// <param name="CreatedAt">UTC time the comment was written.</param>
public sealed record CommentDto(
    long Id,
    string Body,
    long? CourseId,
    string? CourseName,
    string? CourseSlug,
    long? BlogPostId,
    string? BlogPostTitle,
    string? BlogPostSlug,
    long? ParentId,
    Guid AuthorId,
    string AuthorName,
    DateTime CreatedAt);

/// <summary>
/// One row of the comment trash («سطل اشغال»): a soft-deleted comment with its deletion stamp.
/// </summary>
/// <param name="Id">Comment identifier.</param>
/// <param name="Body">The full comment text.</param>
/// <param name="ParentId">Identifier of the parent comment when this is a reply, or null for a root comment.</param>
/// <param name="CourseId">Course identifier when the comment is on a course.</param>
/// <param name="CourseName">Course name when the comment is on a course.</param>
/// <param name="CourseSlug">Course URL segment when the comment is on a course.</param>
/// <param name="BlogPostId">Blog post identifier when the comment is on an article.</param>
/// <param name="BlogPostTitle">Blog post title when the comment is on an article.</param>
/// <param name="BlogPostSlug">Blog post URL segment when the comment is on an article.</param>
/// <param name="AuthorName">Full name of the author.</param>
/// <param name="CreatedAt">UTC time the comment was written.</param>
/// <param name="DeletedAt">UTC timestamp of the soft delete.</param>
/// <param name="DeletedByName">Full name of the account that soft-deleted the comment, when it resolved.</param>
public sealed record CommentTrashItemDto(
    long Id,
    string Body,
    long? ParentId,
    long? CourseId,
    string? CourseName,
    string? CourseSlug,
    long? BlogPostId,
    string? BlogPostTitle,
    string? BlogPostSlug,
    string AuthorName,
    DateTime CreatedAt,
    DateTime? DeletedAt,
    string? DeletedByName);
