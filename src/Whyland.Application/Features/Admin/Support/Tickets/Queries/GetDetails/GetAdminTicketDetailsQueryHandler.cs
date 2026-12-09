namespace Whyland.Application.Features.Admin.Support.Tickets;

/// <summary>Handles <see cref="GetAdminTicketDetailsQuery"/>.</summary>
public sealed class GetAdminTicketDetailsQueryHandler(
    IUnitOfWork unitOfWork,
    ILogger<GetAdminTicketDetailsQueryHandler> logger)
    : IQueryHandler<GetAdminTicketDetailsQuery, AdminTicketDetailsDto>
{
    /// <inheritdoc />
    public async Task<Result<AdminTicketDetailsDto>> Handle(
        GetAdminTicketDetailsQuery query,
        CancellationToken ct)
    {
        try
        {
            var details = await unitOfWork.TicketQueryRepository.GetAdminDetailsAsync(query.TicketId, ct);
            return details is null
                ? TicketErrors.NotFound(query.TicketId)
                : Result<AdminTicketDetailsDto>.Success(details);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Reading admin ticket details {TicketId} failed.", query.TicketId.Value);
            return TicketErrors.ListFailed();
        }
    }
}
