namespace Whyland.Application.Features.Admin.Support.Tickets;

/// <summary>Validates <see cref="GetAdminTicketDetailsQuery"/> before executing the lookup.</summary>
public sealed class GetAdminTicketDetailsQueryValidator : AbstractValidator<GetAdminTicketDetailsQuery>
{
    /// <summary>Defines the validation rules for <see cref="GetAdminTicketDetailsQuery"/>.</summary>
    public GetAdminTicketDetailsQueryValidator()
    {
        RuleFor(x => x.TicketId.Value)
            .NotEmpty()
            .WithName("شناسه تیکت");
    }
}
