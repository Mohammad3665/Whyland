using Whyland.Application.Common.Interfaces.Services;

namespace Whyland.Infrastructure.Payments;

/// <summary>
/// The built-in simulated gateway (s9.8): it opens an attempt without leaving the process and sends the
/// browser to a local page where the person chooses success or failure.
/// </summary>
/// <remarks>
/// <para>
/// It exists so the whole checkout — request, redirect, callback, settlement, invoice — can be exercised
/// without a real provider or a network. It serves two cases: the direct bank gateway and SnappPay,
/// which are display-only methods in this version, and a deployment configured with
/// <c>Payment:Provider = "Simulated"</c>. A deployment that uses it for a real provider must never run
/// in production: it would take any order as paid.
/// </para>
/// <para>
/// Verification always succeeds because the page's choice is the outcome: a refusal is reported by the
/// callback itself (the real providers do the same, answering <c>Status=NOK</c> without a payment).
/// </para>
/// </remarks>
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
