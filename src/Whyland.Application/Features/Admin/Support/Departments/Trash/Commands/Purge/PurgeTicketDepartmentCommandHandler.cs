using Microsoft.EntityFrameworkCore;

namespace Whyland.Application.Features.Admin.Support.Departments.Trash;

/// <summary>Handles <see cref="PurgeTicketDepartmentCommand"/>.</summary>
public sealed class PurgeTicketDepartmentCommandHandler(
    IUnitOfWork unitOfWork,
    ILogger<PurgeTicketDepartmentCommandHandler> logger)
    : ICommandHandler<PurgeTicketDepartmentCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(PurgeTicketDepartmentCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.TicketDepartmentCommandRepository;
        var department = await repository.GetDeletedByIdAsync(command.Id, ct);
        if (department is null)
            return TicketDepartmentErrors.NotFound(command.Id);

        if (await repository.IsReferencedAsync(command.Id, ct))
            return TicketDepartmentErrors.InUse();

        repository.Purge(department);

        try
        {
            var saved = await unitOfWork.SaveAsync(ct);
            return saved.IsFailure ? TicketDepartmentErrors.PurgeFailed() : Result.Success();
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Purging support department {DepartmentId} failed.", command.Id.Value);
            return TicketDepartmentErrors.PurgeFailed();
        }
    }
}
