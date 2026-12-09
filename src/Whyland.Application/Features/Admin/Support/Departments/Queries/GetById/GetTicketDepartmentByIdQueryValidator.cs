namespace Whyland.Application.Features.Admin.Support.Departments;

/// <summary>Validates <see cref="GetTicketDepartmentByIdQuery"/> before executing the lookup.</summary>
public sealed class GetTicketDepartmentByIdQueryValidator : AbstractValidator<GetTicketDepartmentByIdQuery>
{
    /// <summary>Defines the validation rules for <see cref="GetTicketDepartmentByIdQuery"/>.</summary>
    public GetTicketDepartmentByIdQueryValidator()
    {
        RuleFor(x => x.Id.Value)
            .WhylandGreaterThan(0L)
            .WithName("شناسه دپارتمان");
    }
}
