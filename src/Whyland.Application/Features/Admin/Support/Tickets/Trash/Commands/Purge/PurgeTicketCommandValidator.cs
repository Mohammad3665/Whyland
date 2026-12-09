namespace Whyland.Application.Features.Admin.Support.Tickets.Trash;

/// <summary>Validates <see cref="PurgeTicketCommand"/>.</summary>
public sealed class PurgeTicketCommandValidator : AbstractValidator<PurgeTicketCommand>
{
    /// <summary>Configures the validation rules for the ticket identifier.</summary>
    public PurgeTicketCommandValidator()
    {
        RuleFor(x => x.Id.Value)
            .NotEmpty()
            .WithName("شناسه تیکت");
    }
}
