using Microsoft.EntityFrameworkCore;

namespace Whyland.Application.Features.Admin.Support.Departments;

/// <summary>Handles <see cref="UpdateTicketDepartmentCommand"/>.</summary>
public sealed class UpdateTicketDepartmentCommandHandler(
    IUnitOfWork unitOfWork,
    ILogger<UpdateTicketDepartmentCommandHandler> logger)
    : ICommandHandler<UpdateTicketDepartmentCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(UpdateTicketDepartmentCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.TicketDepartmentCommandRepository;
        var department = await repository.GetByIdAsync(command.Id, ct);
        if (department is null)
            return TicketDepartmentErrors.NotFound(command.Id);

        var trimmedName = command.Name.Trim();
        if (await repository.ExistsByNameAsync(trimmedName, command.Id, ct))
            return TicketDepartmentErrors.DuplicateName(trimmedName);

        var updated = department.Update(command.Name, command.Description, command.IsActive, command.DisplayOrder);
        if (updated.IsFailure)
            return updated.Error;

        try
        {
            var saved = await unitOfWork.SaveAsync(ct);
            return saved.IsFailure ? TicketDepartmentErrors.UpdateFailed() : Result.Success();
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Updating support department {DepartmentId} failed.", command.Id.Value);
            return TicketDepartmentErrors.UpdateFailed();
        }
    }
}
