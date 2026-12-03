using Whyland.Domain.Model.Catalog.Course.Identifiers;
using Whyland.Domain.Model.Interactions.Comment.Errors;

namespace Whyland.Application.Features.Public.Interactions.Comments.Commands.CreateCourseComment;

/// <summary>
/// Handles <see cref="CreateCourseCommentCommand"/>: the course must be published, a reply must
/// answer a comment of the same course, and the comment itself is built by the domain.
/// </summary>
/// <param name="unitOfWork">Gives access to the comment repositories.</param>
public sealed class CreateCourseCommentCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<CreateCourseCommentCommand, long>
{
    /// <summary>Creates the comment.</summary>
    /// <param name="command">The target, the author and the text.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The new comment identifier, or the reason it was refused.</returns>
    public async Task<Result<long>> Handle(CreateCourseCommentCommand command, CancellationToken ct)
    {
        if (!await unitOfWork.CommentQueryRepository.CourseExistsAsync(command.CourseId, ct))
            return CommentErrors.CourseNotFound(command.CourseId);

        return await PublicCommentSupport.CreateAsync(
            unitOfWork,
            command.Body,
            CourseId.From(command.CourseId),
            blogPostId: null,
            command.AuthorId,
            command.ParentId,
            parent => parent.CourseId?.Value == command.CourseId,
            ct);
    }
}
