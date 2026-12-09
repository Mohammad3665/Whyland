namespace Whyland.Application.Features.Admin.Support.Tickets.Trash;

/// <summary>Validates <see cref="RestoreTicketCommand"/>.</summary>
public sealed class RestoreTicketCommandValidator : AbstractValidator<RestoreTicketCommand>
{
    /// <summary>Configures the validation rules for the ticket identifier.</summary>
    public RestoreTicketCommandValidator()
    {
        RuleFor(x => x.Id.Value)
            .NotEmpty()
            .WithName("شناسه تیکت");
    }
}
