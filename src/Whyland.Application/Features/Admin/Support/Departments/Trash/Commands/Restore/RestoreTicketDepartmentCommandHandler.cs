using Microsoft.EntityFrameworkCore;

namespace Whyland.Application.Features.Admin.Support.Departments.Trash;

/// <summary>Handles <see cref="RestoreTicketDepartmentCommand"/>.</summary>
public sealed class RestoreTicketDepartmentCommandHandler(
    IUnitOfWork unitOfWork,
    ILogger<RestoreTicketDepartmentCommandHandler> logger)
    : ICommandHandler<RestoreTicketDepartmentCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(RestoreTicketDepartmentCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.TicketDepartmentCommandRepository;
        var department = await repository.GetDeletedByIdAsync(command.Id, ct);
        if (department is null)
            return TicketDepartmentErrors.NotFound(command.Id);

        if (await repository.ExistsByNameAsync(department.Name, command.Id, ct))
            return TicketDepartmentErrors.DuplicateName(department.Name);

        repository.Restore(department);

        try
        {
            var saved = await unitOfWork.SaveAsync(ct);
            return saved.IsFailure ? TicketDepartmentErrors.RestoreFailed() : Result.Success();
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Restoring support department {DepartmentId} failed.", command.Id.Value);
            return TicketDepartmentErrors.RestoreFailed();
        }
    }
}
