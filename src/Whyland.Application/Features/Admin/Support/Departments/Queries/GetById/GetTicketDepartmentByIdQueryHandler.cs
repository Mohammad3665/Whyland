namespace Whyland.Application.Features.Admin.Support.Departments;

/// <summary>Handles <see cref="GetTicketDepartmentByIdQuery"/>.</summary>
public sealed class GetTicketDepartmentByIdQueryHandler(
    IUnitOfWork unitOfWork,
    ILogger<GetTicketDepartmentByIdQueryHandler> logger)
    : IQueryHandler<GetTicketDepartmentByIdQuery, TicketDepartmentDto>
{
    /// <inheritdoc />
    public async Task<Result<TicketDepartmentDto>> Handle(
        GetTicketDepartmentByIdQuery query,
        CancellationToken ct)
    {
        try
        {
            var row = await unitOfWork.TicketDepartmentQueryRepository.GetByIdAsync(query.Id, ct);
            return row is null
                ? TicketDepartmentErrors.NotFound(query.Id)
                : Result<TicketDepartmentDto>.Success(row);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Reading support department {DepartmentId} failed.", query.Id.Value);
            return TicketDepartmentErrors.ListFailed();
        }
    }
}
