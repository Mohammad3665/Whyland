namespace Whyland.Application.Features.Support.Tickets.Queries.GetDepartmentOptions;

/// <summary>Handles <see cref="GetSupportDepartmentOptionsQuery"/>.</summary>
public sealed class GetSupportDepartmentOptionsQueryHandler(
    IUnitOfWork unitOfWork,
    ILogger<GetSupportDepartmentOptionsQueryHandler> logger)
    : IQueryHandler<GetSupportDepartmentOptionsQuery, IReadOnlyList<TicketDepartmentWithTopicsOptionDto>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<TicketDepartmentWithTopicsOptionDto>>> Handle(
        GetSupportDepartmentOptionsQuery query,
        CancellationToken ct)
    {
        try
        {
            var options = await unitOfWork.TicketDepartmentQueryRepository.GetActiveWithTopicsAsync(ct);
            return Result<IReadOnlyList<TicketDepartmentWithTopicsOptionDto>>.Success(options);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Reading active support departments and topics failed.");
            return TicketDepartmentErrors.ListFailed();
        }
    }
}
