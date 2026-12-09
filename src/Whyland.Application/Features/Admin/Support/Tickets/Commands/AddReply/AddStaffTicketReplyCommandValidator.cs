namespace Whyland.Application.Features.Admin.Support.Tickets;

/// <summary>Validates <see cref="AddStaffTicketReplyCommand"/>.</summary>
public sealed class AddStaffTicketReplyCommandValidator : AbstractValidator<AddStaffTicketReplyCommand>
{
    /// <summary>Configures validation rules for a staff reply.</summary>
    public AddStaffTicketReplyCommandValidator()
    {
        RuleFor(x => x.Body)
            .WhylandRequired()
            .WhylandMaxLen(TicketMessage.MaxBodyLength)
            .WithName("متن پاسخ");
    }
}
