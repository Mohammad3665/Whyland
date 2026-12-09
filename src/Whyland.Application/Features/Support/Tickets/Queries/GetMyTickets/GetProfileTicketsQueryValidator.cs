namespace Whyland.Application.Features.Support.Tickets.Queries.GetMyTickets;

/// <summary>Validates <see cref="GetProfileTicketsQuery"/> before reading the list.</summary>
public sealed class GetProfileTicketsQueryValidator : AbstractValidator<GetProfileTicketsQuery>
{
    /// <summary>Configures the validation rules for the paging values.</summary>
    public GetProfileTicketsQueryValidator()
    {
        RuleFor(x => x.PageNumber)
            .WhylandGreaterThan(0)
            .WithName("شماره صفحه");

        RuleFor(x => x.PageSize)
            .WhylandGreaterThan(0)
            .WithName("تعداد در صفحه");
    }
}
