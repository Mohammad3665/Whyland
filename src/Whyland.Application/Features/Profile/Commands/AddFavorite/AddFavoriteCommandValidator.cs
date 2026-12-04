namespace Whyland.Application.Features.Profile.Commands.AddFavorite;

/// <summary>Validates that the heart button names the course it wants saved.</summary>
public sealed class AddFavoriteCommandValidator : AbstractValidator<AddFavoriteCommand>
{
    /// <summary>Configures the validation rules for the target course.</summary>
    public AddFavoriteCommandValidator()
    {
        RuleFor(x => x.CourseId.Value)
            .WhylandGreaterThan(0)
            .WithName("دوره");
    }
}
