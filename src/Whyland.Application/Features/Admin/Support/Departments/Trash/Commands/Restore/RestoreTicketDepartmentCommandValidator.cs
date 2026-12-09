namespace Whyland.Application.Features.Admin.Support.Departments.Trash;

/// <summary>Validates <see cref="RestoreTicketDepartmentCommand"/>.</summary>
public sealed class RestoreTicketDepartmentCommandValidator : AbstractValidator<RestoreTicketDepartmentCommand>
{
    /// <summary>Configures the validation rules for the department identifier.</summary>
    public RestoreTicketDepartmentCommandValidator()
    {
        RuleFor(x => x.Id.Value)
            .WhylandGreaterThan(0L)
            .WithName("شناسه دپارتمان");
    }
}
