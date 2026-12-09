namespace Whyland.Application.Features.Support.Tickets.Commands.AddCustomerReply;

/// <summary>Validates <see cref="AddCustomerTicketReplyCommand"/>.</summary>
public sealed class AddCustomerTicketReplyCommandValidator : AbstractValidator<AddCustomerTicketReplyCommand>
{
    /// <summary>Configures validation rules for a customer reply.</summary>
    public AddCustomerTicketReplyCommandValidator()
    {
        RuleFor(x => x.Body)
            .WhylandRequired()
            .WhylandMaxLen(TicketMessage.MaxBodyLength)
            .WithName("متن پیام");
    }
}
