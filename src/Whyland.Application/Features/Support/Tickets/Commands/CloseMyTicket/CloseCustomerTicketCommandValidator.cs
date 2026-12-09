namespace Whyland.Application.Features.Support.Tickets.Commands.CloseMyTicket;

/// <summary>Validates <see cref="CloseCustomerTicketCommand"/>.</summary>
public sealed class CloseCustomerTicketCommandValidator : AbstractValidator<CloseCustomerTicketCommand>
{
    /// <summary>Configures validation rules for closing a ticket.</summary>
    public CloseCustomerTicketCommandValidator()
    {
        RuleFor(x => x.TicketId.Value)
            .NotEmpty()
            .WithName("شناسه تیکت");
    }
}
