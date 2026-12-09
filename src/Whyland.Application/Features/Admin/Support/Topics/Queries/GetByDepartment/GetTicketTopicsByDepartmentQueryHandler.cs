namespace Whyland.Application.Features.Admin.Support.Topics;

/// <summary>Handles <see cref="GetTicketTopicsByDepartmentQuery"/>.</summary>
public sealed class GetTicketTopicsByDepartmentQueryHandler(
    IUnitOfWork unitOfWork,
    ILogger<GetTicketTopicsByDepartmentQueryHandler> logger)
    : IQueryHandler<GetTicketTopicsByDepartmentQuery, IReadOnlyList<TicketTopicListItemDto>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<TicketTopicListItemDto>>> Handle(
        GetTicketTopicsByDepartmentQuery query,
        CancellationToken ct)
    {
        try
        {
            var rows = await unitOfWork.TicketTopicQueryRepository.GetByDepartmentAsync(query.DepartmentId, ct);
            return Result<IReadOnlyList<TicketTopicListItemDto>>.Success(rows);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Reading support topics for department {DepartmentId} failed.", query.DepartmentId.Value);
            return TicketTopicErrors.ListFailed();
        }
    }
}
