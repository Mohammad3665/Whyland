using Whyland.Domain.Model.Interactions.Comment.Entities;

namespace Whyland.Application.Features.Public.Interactions.Comments.Commands.CreateBlogComment;

/// <summary>Validates <see cref="CreateBlogCommentCommand"/> against the comment limits before the handler runs, so an empty or oversized body never reaches the domain.</summary>
public sealed class CreateBlogCommentCommandValidator : AbstractValidator<CreateBlogCommentCommand>
{
    /// <summary>Configures validation rules for blog post comments.</summary>
    /// <returns>The resulting value.</returns>
    public CreateBlogCommentCommandValidator()
    {
        RuleFor(x => x.BlogPostId)
            .WhylandGreaterThan(0)
            .WithName("مقاله");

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
