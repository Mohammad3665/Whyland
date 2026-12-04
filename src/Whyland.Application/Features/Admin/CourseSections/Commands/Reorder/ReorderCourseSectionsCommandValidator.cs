namespace Whyland.Application.Features.Admin.CourseSections.Commands.Reorder;

/// <summary>Validates <see cref="ReorderCourseSectionsCommand"/> before executing the reorder.</summary>
public sealed class ReorderCourseSectionsCommandValidator : AbstractValidator<ReorderCourseSectionsCommand>
{
    /// <summary>Configures the validation rules for the course and the section ids sent by drag &amp; drop.</summary>
    /// <returns>The resulting value.</returns>
    public ReorderCourseSectionsCommandValidator()
    {
        RuleFor(x => x.CourseId.Value)
            .WhylandGreaterThan(0)
            .WithName("شناسه دوره");

        RuleFor(x => x.OrderedIds.Select(id => id.Value))
            .NotNull().WithMessage("ترتیب سرفصل‌ها ارسال نشده است.")
            .NotEmpty().WithMessage("ترتیب سرفصل‌ها خالی ارسال شده است.")
            .Must(ids => ids.All(id => id > 0)).WithMessage("شناسه سرفصل ارسال‌شده نامعتبر است.");
    }
}
