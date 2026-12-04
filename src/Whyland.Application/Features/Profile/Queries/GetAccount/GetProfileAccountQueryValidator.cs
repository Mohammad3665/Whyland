namespace Whyland.Application.Features.Profile.Queries.GetAccount;

/// <summary>Validates <see cref="GetProfileAccountQuery"/> before the account row is read: the dashboard must never ask the repository for the zero account.</summary>
public sealed class GetProfileAccountQueryValidator : AbstractValidator<GetProfileAccountQuery>
{
    /// <summary>Configures the validation rules for the account identifier.</summary>
    /// <returns>The resulting value.</returns>
    public GetProfileAccountQueryValidator()
    {
        RuleFor(x => x.UserId.Value)
            .WhylandRequired()
            .WithName("کاربر");
    }
}
