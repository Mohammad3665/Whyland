namespace Whyland.Application.Features.Admin.Support.Tickets;

/// <summary>Validates <see cref="DeleteTicketCommand"/> before deletion.</summary>
public sealed class DeleteTicketCommandValidator : AbstractValidator<DeleteTicketCommand>
{
    /// <summary>Configures the validation rules for the ticket identifier.</summary>
    public DeleteTicketCommandValidator()
    {
        RuleFor(x => x.TicketId.Value)
            .NotEmpty()
            .WithName("شناسه تیکت");
    }
}
