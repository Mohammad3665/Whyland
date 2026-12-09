namespace Whyland.Application.Features.Support.Tickets.Queries.GetMyTicketDetails;

/// <summary>Handles <see cref="GetProfileTicketDetailsQuery"/>.</summary>
public sealed class GetProfileTicketDetailsQueryHandler(
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    IOptions<SupportOptions> options,
    ILogger<GetProfileTicketDetailsQueryHandler> logger)
    : IQueryHandler<GetProfileTicketDetailsQuery, ProfileTicketDetailsDto>
{
    private readonly SupportOptions _options = options.Value;

    /// <inheritdoc />
    public async Task<Result<ProfileTicketDetailsDto>> Handle(
        GetProfileTicketDetailsQuery query,
        CancellationToken ct)
    {
        try
        {
            var details = await unitOfWork.TicketQueryRepository.GetDetailsForUserAsync(
                query.UserId,
                query.TicketId,
                timeProvider.GetUtcNow().UtcDateTime,
                _options.ReopenWindowDays,
                ct);

            return details is null
                ? TicketErrors.NotFound(query.TicketId)
                : Result<ProfileTicketDetailsDto>.Success(details);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Reading profile ticket details {TicketId} failed.", query.TicketId.Value);
            return TicketErrors.ListFailed();
        }
    }
}
