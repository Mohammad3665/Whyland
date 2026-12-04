using Whyland.Domain.Model.Interactions.Comment.Entities;

namespace Whyland.Application.Features.Public.Interactions.Comments.Commands.CreateCourseComment;

/// <summary>Validates <see cref="CreateCourseCommentCommand"/> against the comment limits before the handler runs, so an empty or oversized body never reaches the domain.</summary>
public sealed class CreateCourseCommentCommandValidator : AbstractValidator<CreateCourseCommentCommand>
{
    /// <summary>Defines the validation rules for <see cref="CreateCourseCommentCommand"/>.</summary>
    /// <returns>The resulting value.</returns>
    public CreateCourseCommentCommandValidator()
    {
        RuleFor(x => x.CourseId)
            .WhylandGreaterThan(0)
            .WithName("دوره");

        RuleFor(x => x.AuthorId)
            .NotEmpty()
            .WithName("نویسنده");

        RuleFor(x => x.Body)
            .WhylandRequired()
            .WhylandMaxLen(Comment.MaxBodyLength)
            .WithName("متن دیدگاه");

        RuleFor(x => x.ParentId)
            .GreaterThan(0)
            .When(x => x.ParentId is not null)
            .WithName("دیدگاه پاسخ");
    }
}
