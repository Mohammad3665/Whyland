namespace Whyland.Application.Features.Admin.Support.Departments;

/// <summary>Validates <see cref="UpdateTicketDepartmentCommand"/>.</summary>
public sealed class UpdateTicketDepartmentCommandValidator : AbstractValidator<UpdateTicketDepartmentCommand>
{
    /// <summary>Configures validation rules.</summary>
    public UpdateTicketDepartmentCommandValidator()
    {
        RuleFor(x => x.Id.Value)
            .WhylandGreaterThan(0L)
            .WithName("شناسه دپارتمان");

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
