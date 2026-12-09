namespace Whyland.Application.Features.Admin.Support.Topics;

/// <summary>Validates <see cref="CreateTicketTopicCommand"/>.</summary>
public sealed class CreateTicketTopicCommandValidator : AbstractValidator<CreateTicketTopicCommand>
{
    /// <summary>Configures validation rules.</summary>
    public CreateTicketTopicCommandValidator()
    {
        RuleFor(x => x.DepartmentId.Value)
            .WhylandGreaterThan(0L)
            .WithName("دپارتمان");

        RuleFor(x => x.Title)
            .WhylandRequired()
            .WhylandMaxLen(TicketTopic.MaxTitleLength)
            .WithName("عنوان موضوع");

        RuleFor(x => x.DisplayOrder)
            .WhylandGreaterThanOrEqualTo(0)
            .WithName("ترتیب نمایش");
    }
}
