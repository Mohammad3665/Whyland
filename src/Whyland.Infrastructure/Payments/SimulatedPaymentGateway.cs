using Whyland.Application.Common.Interfaces.Services;

namespace Whyland.Infrastructure.Payments;

/// <summary>The built-in simulated gateway: it opens an attempt without leaving the process and sends the browser to a local page where the person chooses success or failure.</summary>
/// <param name="configuration">Source of the local page the browser is sent to.</param>
public sealed class SimulatedPaymentGateway(IConfiguration configuration) : IPaymentGateway
{
    /// <inheritdoc />
    public string Name => "simulated";

    /// <inheritdoc />
    public Task<Result<PaymentGatewayRequest>> RequestAsync(
        PaymentGatewayRequestInput request,
        CancellationToken ct = default)
    {
        // Shaped like a real provider handle, so the callback resolves it the same way.
        var authority = $"SIM{Guid.NewGuid():N}";

        var basePath = configuration["Payment:SimulatorUrl"];
        if (string.IsNullOrWhiteSpace(basePath))
            basePath = "/Checkout/Simulate";

        var redirectUrl = $"{basePath.TrimEnd('/')}/{authority}";

        return Task.FromResult(Result<PaymentGatewayRequest>.Success(
            new PaymentGatewayRequest(authority, redirectUrl)));
    }

    /// <inheritdoc />
    public Task<Result<PaymentGatewayVerification>> VerifyAsync(
        PaymentGatewayVerificationInput request,
        CancellationToken ct = default)
    {
        // The handle doubles as the reference; it is unique per attempt and fits the stored column.
        return Task.FromResult(Result<PaymentGatewayVerification>.Success(
            new PaymentGatewayVerification(true, request.Authority, null)));
    }
}
