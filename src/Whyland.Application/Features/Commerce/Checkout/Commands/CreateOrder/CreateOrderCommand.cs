using Whyland.Application.Common.Observability;
using Whyland.Application.Features.Commerce.Cart;
using Whyland.Domain.Model.Commerce.Order.ValueObjects;
using Whyland.Shared.Dtos.Commerce.Checkout;

namespace Whyland.Application.Features.Commerce.Checkout.Commands.CreateOrder;

/// <summary>
/// Command that turns the priced cart into a pending order and starts its payment (s13.4.2).
/// </summary>
/// <param name="UserId">The account buying; taken from the cookie, never from the form.</param>
/// <param name="PaymentMethod">The gateway the customer chose (s9.8).</param>
/// <param name="CallbackUrl">
/// The absolute address the provider returns the browser to. The host composes it from its own origin,
/// because the application layer must not guess a public address.
/// </param>
public sealed record CreateOrderCommand(
    UserId UserId,
    PaymentMethod PaymentMethod,
    string CallbackUrl) : ICommand<CheckoutPaymentRequestDto>;

/// <summary>
/// Handles <see cref="CreateOrderCommand"/>: re-validates the cart and the coupon, freezes the prices
/// into an order, reserves the coupon use, opens the payment and returns the gateway address.
/// </summary>
/// <remarks>
/// <para>
/// The whole use case is one <see cref="IUnitOfWorkTransactionHandler.ExecuteAsync{T}"/> call, so the
/// customer check, the conditional coupon reservation, the order, the payment, the gateway attempt and
/// the stored authority land together or not at all. That is what keeps a checkout from taking a coupon
/// use it does not turn into an order, and what stops two simultaneous checkouts from passing the usage
/// limit (s9.4.12).
/// </para>
/// <para>
/// A gateway refusal returns a failure, so the unit rolls back: no order row, no payment row and no
/// coupon use are left behind. The basket is deliberately untouched, so the customer can retry with the
/// same coupon (s13.4.3); it is emptied only when the payment is confirmed.
/// </para>
/// </remarks>
/// <param name="pricing">Prices the cart the one way the application does.</param>
/// <param name="transactions">Runs the whole checkout as one unit of work.</param>
/// <param name="gateways">Chooses the gateway the chosen method is settled with (s9.8).</param>
/// <param name="options">Pending window and the description sent to the provider.</param>
/// <param name="timeProvider">The clock the order window and the coupon window are measured against.</param>
/// <param name="logger">Records a gateway refusal with the identifiers needed to follow it.</param>
public sealed class CreateOrderCommandHandler(
    CartPricing pricing,
    IUnitOfWorkTransactionHandler transactions,
    IPaymentGatewaySelector gateways,
    IOptions<PaymentOptions> options,
    TimeProvider timeProvider,
    ILogger<CreateOrderCommandHandler> logger)
    : ICommandHandler<CreateOrderCommand, CheckoutPaymentRequestDto>
{
    /// <summary>Creates the order and starts the payment, or returns the reason it could not.</summary>
    /// <param name="command">The account, the chosen gateway and the callback address.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    public Task<Result<CheckoutPaymentRequestDto>> Handle(
        CreateOrderCommand command,
        CancellationToken ct) =>
        transactions.ExecuteAsync<CheckoutPaymentRequestDto>(async (uow, token) =>
        {
            var priced = await pricing.PriceAsync(command.UserId, token);

            if (priced.IsFailure)
                return priced.Error;

            var cart = priced.Data!;

            if (cart.Items.Count == 0)
                return CartErrors.Empty();

            if (cart.Subtotal <= 0m || cart.TotalAmount <= 0m)
                return CheckoutErrors.NothingToCharge();

            // The customer snapshot the order is stamped with; a phone number is mandatory before a
            // payable order is created (s5.5, s13.4.1).
            var customer = await uow.CheckoutQueryRepository.GetCustomerAsync(command.UserId, token);

            if (customer is null)
                return CheckoutErrors.AccountNotFound();

            if (string.IsNullOrWhiteSpace(customer.PhoneNumber))
                return CheckoutErrors.PhoneRequired();

            var utcNow = timeProvider.GetUtcNow().UtcDateTime;
            var expiresAt = utcNow.AddMinutes(Math.Max(1, options.Value.PendingOrderExpirationMinutes));

            var lines = cart.Items
                .Select(x => new OrderLine(CourseId.From(x.CourseId), x.FinalPrice ?? 0m, x.Quantity))
                .ToList();

            var coupon = cart.Coupon;

            var created = Order.Create(
                command.UserId,
                lines,
                coupon?.Id,
                cart.CouponDiscount,
                utcNow,
                expiresAt);

            if (created.IsFailure)
                return created.Error;

            var order = created.Data!;

            // The attempt is charged exactly what the order asks for (s9.9).
            var paymentCreated = Payment.Create(order.Id, command.PaymentMethod, order.TotalAmount);

            if (paymentCreated.IsFailure)
                return paymentCreated.Error;

            var payment = paymentCreated.Data!;

            // The conditional reservation: it only lands while the coupon still has a use left.
            if (coupon is not null
                && !await uow.CouponCommandRepository.TryReserveAsync(coupon.Id, token))
            {
                return CouponErrors.NotApplicable();
            }

            await uow.OrderCommandRepository.AddAsync(order, token);
            await uow.PaymentCommandRepository.AddAsync(payment, token);

            var saved = await uow.SaveAsync(token);

            if (saved.IsFailure)
                return CheckoutErrors.PersistenceFailed();

            // ZarinPal opens a real attempt at the provider; the displayed methods open a local demo one.
            var gateway = gateways.For(command.PaymentMethod);

            // The provider is asked for the attempt with the order already written, so a handle it hands
            // back can always be traced to an order.
            var requested = await gateway.RequestAsync(
                new PaymentGatewayRequestInput(
                    payment.Amount,
                    options.Value.Description,
                    command.CallbackUrl,
                    customer.PhoneNumber,
                    customer.Email,
                    order.Id.Value),
                token);

            if (requested.IsFailure)
            {
                logger.LogWarning(
                    "The payment gateway {Gateway} refused to open an attempt for order {OrderId} (amount {Amount}).",
                    gateway.Name,
                    order.Id.Value,
                    payment.Amount);

                return CheckoutErrors.PaymentRequestFailed();
            }

            var attached = payment.AttachAuthority(requested.Data!.Authority);

            if (attached.IsFailure)
                return CheckoutErrors.PaymentRequestFailed();

            var authoritySaved = await uow.SaveAsync(token);

            if (authoritySaved.IsFailure)
                return CheckoutErrors.PersistenceFailed();

            WhylandTelemetry.PurchaseCompleted();

            return new CheckoutPaymentRequestDto(order.Id.Value, requested.Data.RedirectUrl);
        }, ct);
}
