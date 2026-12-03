using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Whyland.Application.Common.Options;
using Whyland.Application.Features.Commerce.Checkout.Services;

namespace Whyland.Infrastructure.Payments;

/// <summary>
/// Periodic background worker that cancels expired pending orders, cancels their pending payment
/// attempts, and releases their reserved coupon usages (s9.6.1).
/// </summary>
/// <param name="scopeFactory">Creates an isolated DI scope per sweep for scoped DbContext/UoW lifetime.</param>
/// <param name="options">Provides the configured sweep interval.</param>
/// <param name="logger">Records startup, shutdown and unexpected sweep failures.</param>
public sealed class PendingOrderExpirationService(
    IServiceScopeFactory scopeFactory,
    IOptions<PaymentOptions> options,
    ILogger<PendingOrderExpirationService> logger) : BackgroundService
{
    /// <summary>Runs the periodic cleanup loop until application shutdown.</summary>
    /// <param name="stoppingToken">Cancelled when the host is stopping.</param>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(1, options.Value.ExpirationSweepIntervalSeconds));

        logger.LogInformation(
            "Pending order expiration worker started with a {IntervalSeconds}s sweep interval.",
            interval.TotalSeconds);

        using var timer = new PeriodicTimer(interval);

        try
        {
            do
            {
                await RunSweepSafeAsync(stoppingToken);
            }
            while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Graceful host shutdown.
        }
    }

    /// <summary>Executes one expiration sweep inside an isolated DI scope, keeping failures contained.</summary>
    /// <param name="ct">A token to cancel the sweep.</param>
    private async Task RunSweepSafeAsync(CancellationToken ct)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var processor = scope.ServiceProvider.GetRequiredService<PendingOrderExpirationProcessor>();
            await processor.ProcessExpiredOrdersAsync(ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled error while sweeping expired pending orders.");
        }
    }
}
