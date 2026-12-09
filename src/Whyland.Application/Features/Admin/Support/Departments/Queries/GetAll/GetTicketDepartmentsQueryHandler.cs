namespace Whyland.Application.Features.Admin.Support.Departments;

/// <summary>Handles <see cref="GetTicketDepartmentsQuery"/>.</summary>
public sealed class GetTicketDepartmentsQueryHandler(
    IUnitOfWork unitOfWork,
    ILogger<GetTicketDepartmentsQueryHandler> logger)
    : IQueryHandler<GetTicketDepartmentsQuery, IReadOnlyList<TicketDepartmentListItemDto>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<TicketDepartmentListItemDto>>> Handle(
        GetTicketDepartmentsQuery query,
        CancellationToken ct)
    {
        try
        {
            var rows = await unitOfWork.TicketDepartmentQueryRepository.GetAllAsync(ct);
            return Result<IReadOnlyList<TicketDepartmentListItemDto>>.Success(rows);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Reading support departments failed.");
            return TicketDepartmentErrors.ListFailed();
        }
    }
}
