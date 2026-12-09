namespace Whyland.Application.Features.Admin.Support.Departments.Trash;

/// <summary>Handles <see cref="GetDeletedTicketDepartmentsQuery"/>.</summary>
public sealed class GetDeletedTicketDepartmentsQueryHandler(
    IUnitOfWork unitOfWork,
    ILogger<GetDeletedTicketDepartmentsQueryHandler> logger)
    : IQueryHandler<GetDeletedTicketDepartmentsQuery, IReadOnlyList<TicketDepartmentTrashItemDto>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<TicketDepartmentTrashItemDto>>> Handle(
        GetDeletedTicketDepartmentsQuery query,
        CancellationToken ct)
    {
        try
        {
            var rows = await unitOfWork.TicketDepartmentQueryRepository.GetDeletedAsync(ct);
            return Result<IReadOnlyList<TicketDepartmentTrashItemDto>>.Success(rows);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Reading support department trash failed.");
            return TicketDepartmentErrors.ListFailed();
        }
    }
}
