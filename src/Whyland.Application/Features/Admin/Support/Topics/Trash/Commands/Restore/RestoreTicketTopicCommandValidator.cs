namespace Whyland.Application.Features.Admin.Support.Topics.Trash;

/// <summary>Validates <see cref="RestoreTicketTopicCommand"/>.</summary>
public sealed class RestoreTicketTopicCommandValidator : AbstractValidator<RestoreTicketTopicCommand>
{
    /// <summary>Configures the validation rules for the topic identifier.</summary>
    public RestoreTicketTopicCommandValidator()
    {
        RuleFor(x => x.Id.Value)
            .WhylandGreaterThan(0L)
            .WithName("شناسه موضوع");
    }
}
