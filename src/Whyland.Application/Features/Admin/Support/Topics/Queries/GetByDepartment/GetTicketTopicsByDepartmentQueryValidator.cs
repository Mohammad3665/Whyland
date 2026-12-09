namespace Whyland.Application.Features.Admin.Support.Topics;

/// <summary>Validates <see cref="GetTicketTopicsByDepartmentQuery"/> before reading the list.</summary>
public sealed class GetTicketTopicsByDepartmentQueryValidator : AbstractValidator<GetTicketTopicsByDepartmentQuery>
{
    /// <summary>Defines the validation rules for <see cref="GetTicketTopicsByDepartmentQuery"/>.</summary>
    public GetTicketTopicsByDepartmentQueryValidator()
    {
        RuleFor(x => x.DepartmentId.Value)
            .WhylandGreaterThan(0L)
            .WithName("شناسه دپارتمان");
    }
}
