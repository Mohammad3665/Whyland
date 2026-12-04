namespace Whyland.Application.Features.Profile.Queries.GetInvoices;

/// <summary>Validates <see cref="GetProfileInvoicesQuery"/> before the invoice list is read.</summary>
public sealed class GetProfileInvoicesQueryValidator : AbstractValidator<GetProfileInvoicesQuery>
{
    /// <summary>Configures the validation rules for the account identifier.</summary>
    /// <returns>The resulting value.</returns>
    public GetProfileInvoicesQueryValidator()
    {
        RuleFor(x => x.UserId.Value)
            .WhylandRequired()
            .WithName("کاربر");
    }
}
