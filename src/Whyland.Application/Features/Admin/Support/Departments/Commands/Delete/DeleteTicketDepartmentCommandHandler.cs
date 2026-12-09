using Microsoft.EntityFrameworkCore;

namespace Whyland.Application.Features.Admin.Support.Departments;

/// <summary>Handles <see cref="DeleteTicketDepartmentCommand"/>.</summary>
public sealed class DeleteTicketDepartmentCommandHandler(
    IUnitOfWork unitOfWork,
    ILogger<DeleteTicketDepartmentCommandHandler> logger)
    : ICommandHandler<DeleteTicketDepartmentCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(DeleteTicketDepartmentCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.TicketDepartmentCommandRepository;
        var department = await repository.GetByIdAsync(command.Id, ct);
        if (department is null)
            return TicketDepartmentErrors.NotFound(command.Id);

        if (await repository.HasOpenTicketsAsync(command.Id, ct))
            return TicketDepartmentErrors.HasOpenTickets();

        repository.SoftDelete(department);

        try
        {
            var saved = await unitOfWork.SaveAsync(ct);
            return saved.IsFailure ? TicketDepartmentErrors.SoftDeleteFailed() : Result.Success();
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Soft-deleting support department {DepartmentId} failed.", command.Id.Value);
            return TicketDepartmentErrors.SoftDeleteFailed();
        }
    }
}
