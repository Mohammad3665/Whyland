namespace Whyland.Application.Features.Admin.CourseFaqs.Commands.Delete;

/// <summary>Validates <see cref="DeleteCourseFaqCommand"/> fields before deletion.</summary>
public sealed class DeleteCourseFaqCommandValidator : AbstractValidator<DeleteCourseFaqCommand>
{
    /// <summary>Configures the validation rule for the question identifier.</summary>
    /// <returns>The resulting value.</returns>
    public DeleteCourseFaqCommandValidator()
    {
        RuleFor(x => x.Id.Value)
            .WhylandGreaterThan(0)
            .WithName("شناسه");
    }
}
