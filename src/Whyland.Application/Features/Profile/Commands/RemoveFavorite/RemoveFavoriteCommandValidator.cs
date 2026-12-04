namespace Whyland.Application.Features.Profile.Commands.RemoveFavorite;

/// <summary>Validates that the remove button names the course it wants taken off the wishlist.</summary>
public sealed class RemoveFavoriteCommandValidator : AbstractValidator<RemoveFavoriteCommand>
{
    /// <summary>Configures the validation rules for the target course.</summary>
    /// <returns>The resulting value.</returns>
    public RemoveFavoriteCommandValidator()
    {
        RuleFor(x => x.CourseId.Value)
            .WhylandGreaterThan(0)
            .WithName("دوره");
    }
}
