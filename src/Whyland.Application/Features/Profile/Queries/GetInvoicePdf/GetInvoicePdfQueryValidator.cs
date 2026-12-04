namespace Whyland.Application.Features.Profile.Queries.GetInvoicePdf;

/// <summary>Validates <see cref="GetInvoicePdfQuery"/> before anything is read: a missing route value must be reported, not turned into a read of the zero identifier.</summary>
public sealed class GetInvoicePdfQueryValidator : AbstractValidator<GetInvoicePdfQuery>
{
    /// <summary>Configures the validation rules for the account and the invoice.</summary>
    /// <returns>The resulting value.</returns>
    public GetInvoicePdfQueryValidator()
    {
        RuleFor(x => x.UserId.Value)
            .WhylandRequired()
            .WithName("کاربر");

        RuleFor(x => x.InvoiceId.Value)
            .WhylandRequired()
            .WithName("فاکتور");
    }
}
