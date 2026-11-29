using Whyland.Domain.Model.Commerce.Payment.Enums;

namespace Whyland.Application.Common.Interfaces.Services;

/// <summary>
/// Chooses the gateway that settles one payment method (s9.8): the real provider for the methods it
/// serves, the in-process demo gateway for the methods this version only displays.
/// </summary>
/// <remarks>
/// The choice is made from the method stored on the attempt, so a callback always verifies with the
/// same gateway that opened it, even after the configured provider changes.
/// </remarks>
public interface IPaymentGatewaySelector
{
    /// <summary>Returns the gateway responsible for the chosen method.</summary>
    /// <param name="method">The method the customer picked.</param>
    IPaymentGateway For(PaymentMethod method);
}
