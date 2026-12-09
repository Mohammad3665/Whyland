namespace Whyland.Application.Features.Admin.Support.Topics;

/// <summary>Validates <see cref="DeleteTicketTopicCommand"/> before deletion.</summary>
public sealed class DeleteTicketTopicCommandValidator : AbstractValidator<DeleteTicketTopicCommand>
{
    /// <summary>Configures the validation rules for the topic identifier.</summary>
    public DeleteTicketTopicCommandValidator()
    {
        RuleFor(x => x.Id.Value)
            .WhylandGreaterThan(0L)
            .WithName("شناسه موضوع");
    }
}
