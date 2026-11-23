namespace Whyland.Application.Features.Public.Interactions.Comments.Commands.CreateCourseComment;

/// <summary>
/// Writes a comment on a published course, optionally as a reply to another comment of the same
/// course.
/// </summary>
/// <param name="CourseId">The course being commented on.</param>
/// <param name="AuthorId">The signed-in account writing the comment.</param>
/// <param name="Body">The comment text.</param>
/// <param name="ParentId">The comment being answered, or null for a root comment.</param>
public sealed record CreateCourseCommentCommand(
    long CourseId,
    Guid AuthorId,
    string Body,
    long? ParentId = null) : ICommand<long>;
