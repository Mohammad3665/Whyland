namespace Whyland.Application.Features.Admin.Support.Tickets;

/// <summary>Validates <see cref="CloseAdminTicketCommand"/>.</summary>
public sealed class CloseAdminTicketCommandValidator : AbstractValidator<CloseAdminTicketCommand>
{
    /// <summary>Configures validation rules for closing a ticket.</summary>
    public CloseAdminTicketCommandValidator()
    {
        RuleFor(x => x.TicketId.Value)
            .NotEmpty()
            .WithName("شناسه تیکت");

        RuleFor(x => x.StaffId.Value)
            .NotEmpty()
            .WithName("کاربر پشتیبان");
    }
}
