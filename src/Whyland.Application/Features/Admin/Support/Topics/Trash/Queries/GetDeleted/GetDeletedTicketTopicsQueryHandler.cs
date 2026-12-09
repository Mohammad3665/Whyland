namespace Whyland.Application.Features.Admin.Support.Topics.Trash;

/// <summary>Handles <see cref="GetDeletedTicketTopicsQuery"/>.</summary>
public sealed class GetDeletedTicketTopicsQueryHandler(
    IUnitOfWork unitOfWork,
    ILogger<GetDeletedTicketTopicsQueryHandler> logger)
    : IQueryHandler<GetDeletedTicketTopicsQuery, IReadOnlyList<TicketTopicTrashItemDto>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<TicketTopicTrashItemDto>>> Handle(
        GetDeletedTicketTopicsQuery query,
        CancellationToken ct)
    {
        try
        {
            var rows = await unitOfWork.TicketTopicQueryRepository.GetDeletedAsync(query.DepartmentId, ct);
            return Result<IReadOnlyList<TicketTopicTrashItemDto>>.Success(rows);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Reading support topic trash failed.");
            return TicketTopicErrors.ListFailed();
        }
    }
}
