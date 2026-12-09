namespace Whyland.Application.Features.Support.Tickets.Queries.GetMyTicketDetails;

/// <summary>Validates <see cref="GetProfileTicketDetailsQuery"/> before executing the lookup.</summary>
public sealed class GetProfileTicketDetailsQueryValidator : AbstractValidator<GetProfileTicketDetailsQuery>
{
    /// <summary>Defines the validation rules for <see cref="GetProfileTicketDetailsQuery"/>.</summary>
    public GetProfileTicketDetailsQueryValidator()
    {
        RuleFor(x => x.TicketId.Value)
            .NotEmpty()
            .WithName("شناسه تیکت");
    }
}
