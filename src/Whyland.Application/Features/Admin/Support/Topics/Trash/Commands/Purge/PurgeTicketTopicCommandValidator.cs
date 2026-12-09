namespace Whyland.Application.Features.Admin.Support.Topics.Trash;

/// <summary>Validates <see cref="PurgeTicketTopicCommand"/>.</summary>
public sealed class PurgeTicketTopicCommandValidator : AbstractValidator<PurgeTicketTopicCommand>
{
    /// <summary>Configures the validation rules for the topic identifier.</summary>
    public PurgeTicketTopicCommandValidator()
    {
        RuleFor(x => x.Id.Value)
            .WhylandGreaterThan(0L)
            .WithName("شناسه موضوع");
    }
}
