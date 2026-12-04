using Whyland.Application.Common.Interfaces.Services;
using Whyland.Domain.Model.Commerce.Payment.Enums;

namespace Whyland.Infrastructure.Payments;

/// <summary>Routes each payment method to the gateway that can settle it.</summary>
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
