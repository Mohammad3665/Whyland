namespace Whyland.Application.Features.Admin.Support.Topics;

/// <summary>Validates <see cref="UpdateTicketTopicCommand"/>.</summary>
public sealed class UpdateTicketTopicCommandValidator : AbstractValidator<UpdateTicketTopicCommand>
{
    /// <summary>Configures validation rules.</summary>
    public UpdateTicketTopicCommandValidator()
    {
        RuleFor(x => x.Id.Value)
            .WhylandGreaterThan(0L)
            .WithName("شناسه موضوع");

        RuleFor(x => x.Title)
            .WhylandRequired()
            .WhylandMaxLen(TicketTopic.MaxTitleLength)
            .WithName("عنوان موضوع");

        RuleFor(x => x.DisplayOrder)
            .WhylandGreaterThanOrEqualTo(0)
            .WithName("ترتیب نمایش");
    }
}
