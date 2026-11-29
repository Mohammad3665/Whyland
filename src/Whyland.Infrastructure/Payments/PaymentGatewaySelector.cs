using Whyland.Application.Common.Interfaces.Services;
using Whyland.Domain.Model.Commerce.Payment.Enums;

namespace Whyland.Infrastructure.Payments;

/// <summary>
/// Routes each payment method to the gateway that can settle it (s9.8).
/// </summary>
/// <remarks>
/// ZarinPal is the one real integration: its attempts open at the provider (the sandbox by default) and
/// are verified there. The direct bank gateway and SnappPay exist only as demo methods in this version,
/// so they are opened and verified by the in-process simulator, which lets the whole checkout be walked
/// through without a real provider or a network.
/// </remarks>
/// <param name="provider">The gateway selected by configuration; it serves the ZarinPal method.</param>
/// <param name="simulator">The in-process demo gateway.</param>
public sealed class PaymentGatewaySelector(
    IPaymentGateway provider,
    SimulatedPaymentGateway simulator) : IPaymentGatewaySelector
{
    /// <inheritdoc />
    public IPaymentGateway For(PaymentMethod method) =>
        method is PaymentMethod.BankGateway or PaymentMethod.SnappPay ? simulator : provider;
}
