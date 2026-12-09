namespace Whyland.Application.Features.Admin.Support.Tickets;

/// <summary>Validates <see cref="ChangeTicketPriorityCommand"/>.</summary>
public sealed class ChangeTicketPriorityCommandValidator : AbstractValidator<ChangeTicketPriorityCommand>
{
    /// <summary>Configures validation rules for changing the priority.</summary>
    public ChangeTicketPriorityCommandValidator()
    {
        RuleFor(x => x.TicketId.Value)
            .NotEmpty()
            .WithName("شناسه تیکت");

        RuleFor(x => x.Priority)
            .IsInEnum()
            .WithName("اولویت");
    }
}
