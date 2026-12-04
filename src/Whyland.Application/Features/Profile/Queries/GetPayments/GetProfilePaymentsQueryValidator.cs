namespace Whyland.Application.Features.Profile.Queries.GetPayments;

/// <summary>Validates <see cref="GetProfilePaymentsQuery"/> before the payment history is read.</summary>
public sealed class GetProfilePaymentsQueryValidator : AbstractValidator<GetProfilePaymentsQuery>
{
    /// <summary>Configures the validation rules for the account identifier.</summary>
    /// <returns>The resulting value.</returns>
    public GetProfilePaymentsQueryValidator()
    {
        RuleFor(x => x.UserId.Value)
            .WhylandRequired()
            .WithName("کاربر");
    }
}
