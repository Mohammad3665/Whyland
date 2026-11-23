using Whyland.Domain.Model.Catalog.Course.Identifiers;
using Whyland.Domain.Model.Identity.User.Identifiers;
using Whyland.Domain.Model.Interactions.Comment.Errors;
using Whyland.Domain.Model.Interactions.Comment.Identifiers;
using CommentEntity = Whyland.Domain.Model.Interactions.Comment.Entities.Comment;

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

        CommentId? parentId = null;

        if (command.ParentId is { } requestedParent)
        {
            var parent = await unitOfWork.CommentCommandRepository
                .GetByIdAsync(CommentId.From(requestedParent), ct);

            // A reply may only continue the conversation it was opened in: another course's thread,
            // or one already removed, is not a valid parent.
            if (parent is null || parent.CourseId?.Value != command.CourseId)
                return CommentErrors.ParentNotFound(CommentId.From(requestedParent));

            parentId = parent.Id;
        }

        var created = CommentEntity.Create(
            command.Body,
            CourseId.From(command.CourseId),
            blogPostId: null,
            UserId.From(command.AuthorId),
            parentId);

        if (created.IsFailure)
            return created.Error;

        var comment = created.Data!;

        await unitOfWork.CommentCommandRepository.AddAsync(comment, ct);

        var saveResult = await unitOfWork.SaveAsync(ct);
        return saveResult.IsFailure ? CommentErrors.CreateFailed() : comment.Id.Value;
    }
}
