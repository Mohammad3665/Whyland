namespace Whyland.Application.Features.Admin.Support.Departments;

/// <summary>Validates <see cref="CreateTicketDepartmentCommand"/>.</summary>
public sealed class CreateTicketDepartmentCommandValidator : AbstractValidator<CreateTicketDepartmentCommand>
{
    /// <summary>Configures validation rules.</summary>
    public CreateTicketDepartmentCommandValidator()
    {
        RuleFor(x => x.Name)
            .WhylandRequired()
            .WhylandMaxLen(TicketDepartment.MaxNameLength)
            .WithName("نام دپارتمان");

        RuleFor(x => x.Description!)
            .WhylandMaxLen(TicketDepartment.MaxDescriptionLength)
            .When(x => !string.IsNullOrEmpty(x.Description))
            .WithName("توضیحات");

        RuleFor(x => x.DisplayOrder)
            .WhylandGreaterThanOrEqualTo(0)
            .WithName("ترتیب نمایش");
    }
}
