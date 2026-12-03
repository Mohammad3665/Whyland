using Whyland.Application.Common.Abstractions.Caching;
using Whyland.Application.Common.Observability;
using Whyland.Domain.Model.Commerce.Invoice.ValueObjects;

namespace Whyland.Application.Features.Commerce.Checkout.Commands.ProcessPaymentCallback;

/// <summary>
/// Command that handles the gateway's return for one payment attempt (s13.4.3).
/// </summary>
/// <param name="Authority">The provider's handle, as the callback carries it.</param>
/// <param name="GatewayReportsSuccess">
/// Whether the browser says the payment succeeded. This is never trusted on its own: a success is only
/// believed after the provider confirms the money (s9.6).
/// </param>
public sealed record ProcessPaymentCallbackCommand(
    string Authority,
    bool GatewayReportsSuccess) : ICommand<PaymentCallbackResult>;

/// <summary>
/// The outcome of a callback: the order the customer must be shown and whether it is paid.
/// </summary>
/// <param name="OrderId">The order the attempt belonged to.</param>
/// <param name="IsSuccessful">True only when the money was confirmed and the order is paid.</param>
public sealed record PaymentCallbackResult(Guid OrderId, bool IsSuccessful);

/// <summary>
/// Handles <see cref="ProcessPaymentCallbackCommand"/>: verifies the attempt with the provider, then
/// settles the order, grants course access and issues the invoice as one unit of work.
/// </summary>
/// <remarks>
/// <para>
/// The whole callback is one <see cref="IUnitOfWorkTransactionHandler.ExecuteAsync{T}"/> call: reading the
/// attempt, confirming it with the provider, settling the order, granting access and issuing the invoice
/// are one unit. A failure — including recording a refused attempt — rolls that unit back, so an attempt
/// is never left half settled.
/// </para>
/// <para>
/// The step is idempotent (s9.10): a callback that arrives again for an attempt that is already
/// successful returns the same order and writes nothing, so a refresh of the browser's return page can
/// never create a second enrollment, a second invoice or a second charge.
/// </para>
/// <para>
/// When the money was taken for an order whose pending window had already closed, the payment is still
/// recorded — it happened — but no access is granted and no invoice is issued; the case is logged at
/// error level with the identifiers needed to follow it up (s9.6.1).
/// </para>
/// </remarks>
/// <param name="transactions">Runs the whole callback as one unit of work.</param>
/// <param name="gateways">Chooses the gateway that opened the attempt, from the method it stores (s9.8).</param>
/// <param name="cartStore">Empties the basket once the purchase is confirmed (s13.4.3).</param>
/// <param name="timeProvider">The clock the pending window is measured against.</param>
/// <param name="logger">Records the outcome, including the reviewable expired-order case.</param>
public sealed class ProcessPaymentCallbackCommandHandler(
    IUnitOfWorkTransactionHandler transactions,
    IPaymentGatewaySelector gateways,
    ICartStore cartStore,
    TimeProvider timeProvider,
    ILogger<ProcessPaymentCallbackCommandHandler> logger)
    : ICommandHandler<ProcessPaymentCallbackCommand, PaymentCallbackResult>
{
    /// <summary>Settles the attempt and reports the order and its outcome.</summary>
    /// <param name="command">The handle and the browser's claim about the outcome.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    public Task<Result<PaymentCallbackResult>> Handle(
        ProcessPaymentCallbackCommand command,
        CancellationToken ct) =>
        transactions.ExecuteAsync<PaymentCallbackResult>(async (uow, token) =>
        {
            var authority = command.Authority?.Trim() ?? string.Empty;

            if (authority.Length == 0)
                return PaymentErrors.NotFound(authority);

            // The tracked attempt carries the order the settlement works on.
            var payment = await uow.PaymentCommandRepository.GetByAuthorityAsync(authority, token);

            if (payment is null)
                return PaymentErrors.NotFound(authority);

            // The attempt is verified with the same kind of gateway that opened it, so a demo payment is
            // never confirmed by the real provider and vice versa.
            var gateway = gateways.For(payment.PaymentMethod);

            var order = payment.Order;
            var utcNow = timeProvider.GetUtcNow().UtcDateTime;

            if (payment.Status is PaymentStatus.Successful)
            {
                // A replayed callback: the money is already recorded, so the answer is the one the first
                // callback gave and nothing is written (s9.10).
                if (order.Status is OrderStatus.Paid)
                    return new PaymentCallbackResult(order.Id.Value, true);

                logger.LogError(
                    "Payment {PaymentId} of order {OrderId} is successful but the order is {OrderStatus}; "
                    + "the money was taken for an order that can no longer be honoured.",
                    payment.Id.Value,
                    order.Id.Value,
                    order.Status);

                return new PaymentCallbackResult(order.Id.Value, false);
            }

            // The attempt already ended as failed or cancelled; showing its order again changes nothing.
            if (payment.Status is not PaymentStatus.Pending)
                return new PaymentCallbackResult(order.Id.Value, false);

            if (!command.GatewayReportsSuccess)
                return await FailAsync(uow, gateway, payment, token);

            // Only the provider can confirm the money; the query string is just a hint (s9.6).
            var verification = await gateway.VerifyAsync(
                new PaymentGatewayVerificationInput(authority, payment.Amount),
                token);

            if (verification.IsFailure || !verification.Data!.IsSuccessful)
            {
                logger.LogWarning(
                    "The payment gateway {Gateway} did not confirm attempt {Authority} of order {OrderId}: {Reason}",
                    gateway.Name,
                    authority,
                    order.Id.Value,
                    verification.IsFailure ? verification.Error.Code : verification.Data!.FailureReason);

                return await FailAsync(uow, gateway, payment, token);
            }

            var settledAt = timeProvider.GetUtcNow().UtcDateTime;

            if (!order.IsPayable(settledAt)
                || !await uow.OrderCommandRepository.TryMarkPaidAsync(order.Id, settledAt, token))
            {
                // The window closed or the expiration worker settled the order while the gateway
                // check ran. The payment succeeded at the provider so it is still recorded, without
                // granting course access or issuing an invoice (s9.6.1).
                _ = payment.MarkSuccessful(verification.Data.ReferenceNumber ?? authority, settledAt);

                var lateSaved = await uow.SaveAsync(token);

                if (lateSaved.IsFailure)
                    return CheckoutErrors.PersistenceFailed();

                logger.LogError(
                    "Payment {PaymentId} of order {OrderId} was confirmed after the order window closed "
                    + "or exited pending state (expired at {ExpiresAt}); no access was granted and no invoice was issued.",
                    payment.Id.Value,
                    order.Id.Value,
                    order.ExpiresAt);

                return new PaymentCallbackResult(order.Id.Value, false);
            }

            var settled = payment.MarkSuccessful(verification.Data.ReferenceNumber ?? authority, settledAt);

            if (settled.IsFailure)
                return CheckoutErrors.PaymentNotPending();

            // Access is granted once per course: an existing enrollment is left alone (s9.1, s9.2).
            foreach (var item in order.OrderItems)
            {
                if (await uow.UserCourseCommandRepository.ExistsAsync(order.UserId, item.CourseId, token))
                    continue;

                await uow.UserCourseCommandRepository.AddAsync(
                    UserCourse.Grant(order.UserId, item.CourseId, order.Id, settledAt),
                    token);
            }

            var invoice = await uow.InvoiceCommandRepository.GetByOrderAsync(order.Id, token);

            if (invoice is null)
            {
                var issued = await IssueInvoiceAsync(uow, order, payment, settledAt, token);

                if (issued.IsFailure)
                    return issued.Error;
            }

            var saved = await uow.SaveAsync(token);

            if (saved.IsFailure)
                return CheckoutErrors.PersistenceFailed();

            // The basket only goes once the purchase is real; a failed attempt leaves it for a retry (s13.4.3).
            _ = await cartStore.ClearAsync(order.UserId, token);

            WhylandTelemetry.PaymentSucceeded(gateway.Name);

            logger.LogInformation(
                "Order {OrderId} was paid: attempt {PaymentId} settled with reference {Reference}.",
                order.Id.Value,
                payment.Id.Value,
                payment.TrackingNumber);

            return new PaymentCallbackResult(order.Id.Value, true);
        }, ct);

    /// <summary>
    /// Records the refused attempt, fails its order and gives the reserved coupon use back, inside the
    /// same unit of work, so the customer can retry with the same code (s9.4.12, s13.4.3).
    /// </summary>
    /// <param name="uow">The unit of work the callback runs on.</param>
    /// <param name="gateway">The gateway the attempt belongs to.</param>
    /// <param name="payment">The attempt that was refused.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    private async Task<Result<PaymentCallbackResult>> FailAsync(
        IUnitOfWork uow,
        IPaymentGateway gateway,
        Payment payment,
        CancellationToken ct)
    {
        var failedAt = timeProvider.GetUtcNow().UtcDateTime;

        // Atomically transition out of Pending so an overlapping expiration sweep cannot double-release
        // the coupon or flip a cancelled order back to failed.
        if (await uow.OrderCommandRepository.TryMarkFailedAsync(payment.OrderId, failedAt, ct))
        {
            _ = payment.MarkFailed();

            if (payment.Order.CouponId is { } couponId)
                _ = await uow.CouponCommandRepository.ReleaseAsync(couponId, ct);

            var saved = await uow.SaveAsync(ct);

            if (saved.IsFailure)
                return CheckoutErrors.PersistenceFailed();

            WhylandTelemetry.PaymentFailed(gateway.Name);
        }

        return new PaymentCallbackResult(payment.OrderId.Value, false);
    }

    /// <summary>
    /// Issues the invoice for the settled order, freezing the customer and coupon values as they are now.
    /// </summary>
    /// <param name="uow">The unit of work the settlement runs on.</param>
    /// <param name="order">The order that was just paid.</param>
    /// <param name="payment">The confirmed attempt.</param>
    /// <param name="utcNow">The UTC time of issue.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    private async Task<Result> IssueInvoiceAsync(
        IUnitOfWork uow,
        Order order,
        Payment payment,
        DateTime utcNow,
        CancellationToken ct)
    {
        var customer = await uow.CheckoutQueryRepository.GetCustomerAsync(order.UserId, ct);

        var couponCode = order.CouponId is { } couponId
            ? (await uow.CouponCommandRepository.GetByIdAsync(couponId, ct))?.Code
            : null;

        var lines = order.OrderItems
            .Select(x => new InvoiceLine(x.CourseId, x.Course.Name, x.Quantity, x.UnitPrice))
            .ToList();

        var invoice = Invoice.Issue(
            order.Id,
            payment.Id,
            order.UserId,
            InvoiceNumberFor(order.Id, utcNow),
            customer?.FullName ?? string.Empty,
            customer?.PhoneNumber ?? string.Empty,
            customer?.Email ?? string.Empty,
            lines,
            couponCode,
            order.CouponDiscountAmount,
            tax: 0m,
            utcNow);

        if (invoice.IsFailure)
            return invoice.Error;

        await uow.InvoiceCommandRepository.AddAsync(invoice.Data!, ct);

        return Result.Success();
    }

    /// <summary>
    /// Builds the human-readable invoice number: the issue date plus a slice of the order identifier,
    /// which is unique because an order is invoiced once (s10.1).
    /// </summary>
    /// <param name="orderId">The settled order.</param>
    /// <param name="utcNow">The UTC time of issue.</param>
    private static string InvoiceNumberFor(OrderId orderId, DateTime utcNow) =>
        $"WL-{utcNow:yyyyMMdd}-{orderId.Value.ToString("N")[..12].ToUpperInvariant()}";
}
