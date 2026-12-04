using Whyland.Domain.Model.Commerce.Payment.Enums;

namespace Whyland.Application.Common.Interfaces.Services;

/// <summary>Chooses the gateway that settles one payment method: the real provider for the methods it serves, the in-process demo gateway for the methods this version only displays.</summary>
public interface IPaymentGatewaySelector
{
    /// <summary>Returns the gateway responsible for the chosen method.</summary>
    /// <param name="method">The method the customer picked.</param>
    /// <returns>The gateway that handles the method.</returns>
    IPaymentGateway For(PaymentMethod method);
}
