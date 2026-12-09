namespace Whyland.Application.Features.Admin.Support.Departments.Trash;

/// <summary>Validates <see cref="PurgeTicketDepartmentCommand"/>.</summary>
public sealed class PurgeTicketDepartmentCommandValidator : AbstractValidator<PurgeTicketDepartmentCommand>
{
    /// <summary>Configures the validation rules for the department identifier.</summary>
    public PurgeTicketDepartmentCommandValidator()
    {
        RuleFor(x => x.Id.Value)
            .WhylandGreaterThan(0L)
            .WithName("شناسه دپارتمان");
    }
}
