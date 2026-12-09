namespace Whyland.Application.Features.Admin.Support.Departments;

/// <summary>Validates <see cref="DeleteTicketDepartmentCommand"/> before deletion.</summary>
public sealed class DeleteTicketDepartmentCommandValidator : AbstractValidator<DeleteTicketDepartmentCommand>
{
    /// <summary>Configures the validation rules for the department identifier.</summary>
    public DeleteTicketDepartmentCommandValidator()
    {
        RuleFor(x => x.Id.Value)
            .WhylandGreaterThan(0L)
            .WithName("شناسه دپارتمان");
    }
}
