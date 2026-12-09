namespace Whyland.Application.Features.Admin.Support.Tickets;

/// <summary>Validates <see cref="TransferTicketDepartmentCommand"/>.</summary>
public sealed class TransferTicketDepartmentCommandValidator : AbstractValidator<TransferTicketDepartmentCommand>
{
    /// <summary>Configures validation rules for transferring a ticket.</summary>
    public TransferTicketDepartmentCommandValidator()
    {
        RuleFor(x => x.TargetDepartmentId.Value)
            .WhylandGreaterThan(0L)
            .WithName("دپارتمان مقصد");

        RuleFor(x => x.TargetTopicId.Value)
            .WhylandGreaterThan(0L)
            .WithName("موضوع مقصد");
    }
}
