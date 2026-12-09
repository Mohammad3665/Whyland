using Microsoft.EntityFrameworkCore;

namespace Whyland.Application.Features.Admin.Support.Departments;

/// <summary>Handles <see cref="CreateTicketDepartmentCommand"/>.</summary>
public sealed class CreateTicketDepartmentCommandHandler(
    IUnitOfWork unitOfWork,
    ILogger<CreateTicketDepartmentCommandHandler> logger)
    : ICommandHandler<CreateTicketDepartmentCommand, TicketDepartmentId>
{
    /// <inheritdoc />
    public async Task<Result<TicketDepartmentId>> Handle(CreateTicketDepartmentCommand command, CancellationToken ct)
    {
        var trimmedName = command.Name.Trim();
        if (await unitOfWork.TicketDepartmentCommandRepository.ExistsByNameAsync(trimmedName, null, ct))
            return TicketDepartmentErrors.DuplicateName(trimmedName);

        var created = TicketDepartment.Create(command.Name, command.Description, command.IsActive, command.DisplayOrder);
        if (created.IsFailure)
            return created.Error;

        var department = created.Data!;

        try
        {
            await unitOfWork.TicketDepartmentCommandRepository.AddAsync(department, ct);
            var saved = await unitOfWork.SaveAsync(ct);
            return saved.IsFailure ? TicketDepartmentErrors.CreateFailed() : department.Id;
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Creating support department '{Name}' failed.", trimmedName);
            return TicketDepartmentErrors.CreateFailed();
        }
    }
}
