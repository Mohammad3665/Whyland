namespace Whyland.Application.Features.Support.Tickets.Commands.CreateTicket;

/// <summary>Validates <see cref="CreateTicketCommand"/> inputs before hitting the database or file storage.</summary>
public sealed class CreateTicketCommandValidator : AbstractValidator<CreateTicketCommand>
{
    /// <summary>Configures validation rules for opening a ticket.</summary>
    public CreateTicketCommandValidator()
    {
        RuleFor(x => x.DepartmentId.Value)
            .WhylandGreaterThan(0L)
            .WithName("دپارتمان");

        RuleFor(x => x.TopicId.Value)
            .WhylandGreaterThan(0L)
            .WithName("موضوع");

        RuleFor(x => x.Subject)
            .WhylandRequired()
            .WhylandMaxLen(Ticket.MaxSubjectLength)
            .WithName("عنوان تیکت");

        RuleFor(x => x.Body)
            .WhylandRequired()
            .WhylandMaxLen(TicketMessage.MaxBodyLength)
            .WithName("متن پیام");
    }
}
