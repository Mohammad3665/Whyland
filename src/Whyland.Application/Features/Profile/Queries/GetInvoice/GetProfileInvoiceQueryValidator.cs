namespace Whyland.Application.Features.Profile.Queries.GetInvoice;

/// <summary>Validates <see cref="GetProfileInvoiceQuery"/> before the invoice is read: a missing route value must be reported, not turned into a read of the zero identifier.</summary>
public sealed class GetProfileInvoiceQueryValidator : AbstractValidator<GetProfileInvoiceQuery>
{
    /// <summary>Configures the validation rules for the account and the invoice.</summary>
    /// <returns>The resulting value.</returns>
    public GetProfileInvoiceQueryValidator()
    {
        RuleFor(x => x.UserId.Value)
            .WhylandRequired()
            .WithName("کاربر");

        RuleFor(x => x.InvoiceId.Value)
            .WhylandRequired()
            .WithName("فاکتور");
    }
}
