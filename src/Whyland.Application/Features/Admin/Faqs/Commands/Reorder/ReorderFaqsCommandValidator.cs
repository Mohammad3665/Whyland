namespace Whyland.Application.Features.Admin.Faqs.Commands.Reorder;

/// <summary>Validates <see cref="ReorderFaqsCommand"/> before executing the reorder.</summary>
public sealed class ReorderFaqsCommandValidator : AbstractValidator<ReorderFaqsCommand>
{
    /// <summary>Defines the validation rules for <see cref="ReorderFaqsCommand"/>.</summary>
    /// <returns>The resulting value.</returns>
    public ReorderFaqsCommandValidator()
    {
        RuleFor(x => x.OrderedIds.Select(id => id.Value))
            .NotNull().WithMessage("ترتیب سوالات ارسال نشده است.")
            .NotEmpty().WithMessage("ترتیب سوالات خالی ارسال شده است.")
            .Must(ids => ids.All(id => id > 0)).WithMessage("شناسه سوال ارسال‌شده نامعتبر است.");
    }
}
