namespace Whyland.Application.Features.Profile.Queries.GetFavorites;

/// <summary>Validates <see cref="GetProfileFavoritesQuery"/> before the wishlist is read.</summary>
public sealed class GetProfileFavoritesQueryValidator : AbstractValidator<GetProfileFavoritesQuery>
{
    /// <summary>Configures the validation rules for the account identifier.</summary>
    /// <returns>The resulting value.</returns>
    public GetProfileFavoritesQueryValidator()
    {
        RuleFor(x => x.UserId.Value)
            .WhylandRequired()
            .WithName("کاربر");
    }
}
