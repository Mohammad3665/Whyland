using Whyland.Application.Common.Options;

namespace Whyland.Application.Features.Commerce.Checkout.Services;

/// <summary>
/// Cancels unpaid orders whose pending payment window has closed, cancels their pending payment
/// attempts, and returns any reserved coupon use exactly once (s9.6.1).
/// </summary>
/// <param name="unitOfWork">Reads expired pending orders.</param>
/// <param name="transactions">Commits each expired order, its payment cancellation and its coupon release together.</param>
/// <param name="options">Provides batch sizing limits for each sweep.</param>
/// <param name="timeProvider">The UTC clock used to check expiration.</param>
/// <param name="logger">Records completed expirations and per-order recovery failures.</param>
public sealed class PendingOrderExpirationProcessor(
    IUnitOfWork unitOfWork,
    IUnitOfWorkTransactionHandler transactions,
    IOptions<PaymentOptions> options,
    TimeProvider timeProvider,
    ILogger<PendingOrderExpirationProcessor> logger)
{
    /// <summary>Caps how many batches one periodic sweep drains before yielding to the next tick.</summary>
    private const int MaxBatchesPerSweep = 10;

    /// <summary>
    /// Sweeps pending orders whose <c>ExpiresAt</c> has passed and transitions them out of
    /// <see cref="OrderStatus.Pending"/> atomically.
    /// </summary>
    /// <param name="ct">A token to cancel the sweep.</param>
    /// <returns>The total number of orders transitioned to <see cref="OrderStatus.Cancelled"/>.</returns>
    public async Task<int> ProcessExpiredOrdersAsync(CancellationToken ct = default)
    {
        var batchSize = Math.Clamp(options.Value.ExpirationBatchSize, 1, 1000);
        var totalCancelled = 0;

        for (var batchIndex = 0; batchIndex < MaxBatchesPerSweep; batchIndex++)
        {
            ct.ThrowIfCancellationRequested();

            var utcNow = timeProvider.GetUtcNow().UtcDateTime;
            var candidates = await unitOfWork.OrderCommandRepository
                .GetExpiredPendingAsync(utcNow, batchSize, ct);

            if (candidates.Count == 0)
                break;

            var cancelledInBatch = 0;

            foreach (var candidate in candidates)
            {
                ct.ThrowIfCancellationRequested();

                try
                {
                    var settled = await transactions.ExecuteAsync<bool>(async (uow, token) =>
                    {
                        var cancelled = await uow.OrderCommandRepository
                            .TryCancelIfExpiredAsync(candidate.Id, utcNow, token);

                        if (!cancelled)
                            return false;

                        _ = await uow.PaymentCommandRepository
                            .CancelPendingByOrderAsync(candidate.Id, utcNow, token);

                        if (candidate.CouponId is { } couponId)
                            _ = await uow.CouponCommandRepository.ReleaseAsync(couponId, token);

                        return true;
                    }, ct);

                    if (settled.IsSuccess && settled.Data)
                    {
                        totalCancelled++;
                        cancelledInBatch++;
                    }
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    logger.LogError(
                        ex,
                        "Failed to expire pending order {OrderId}; it will be retried on the next sweep.",
                        candidate.Id.Value);
                }
            }

            // Stop when the table has no full batch left, or when no candidate could be transitioned
            // (so repeatedly skipped/errored rows never spin inside a single tick).
            if (candidates.Count < batchSize || cancelledInBatch == 0)
                break;
        }

        if (totalCancelled > 0)
        {
            logger.LogInformation(
                "Expired {CancelledCount} pending order(s) whose payment window closed.",
                totalCancelled);
        }

        return totalCancelled;
    }
}
