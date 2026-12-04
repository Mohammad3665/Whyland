using Whyland.Domain.Common.Errors;

using OrderEntity = Whyland.Domain.Model.Commerce.Order.Entities.Order;

namespace Whyland.Domain.Model.Commerce.Order.Errors;

/// <summary>Every failure the <see cref="OrderEntity"/> aggregate can report.</summary>
public static class OrderErrors
{
    /// <summary>An order without a single course line has nothing to charge for.</summary>
    /// <returns>The error for an empty value.</returns>
    public static DomainError Empty() =>
        DomainError.For<OrderEntity>(nameof(Empty), ErrorType.Validation);

    /// <summary>A line price, the discount or the resulting total is not a valid money amount.</summary>
    /// <returns>The error for an amount the operation cannot use.</returns>
    public static DomainError InvalidAmount() =>
        DomainError.For<OrderEntity>(nameof(InvalidAmount), ErrorType.Validation);

    /// <summary>A line asks for zero or a negative number of seats, which is not a purchase.</summary>
    /// <param name="courseId">The course whose line carries the impossible quantity.</param>
    /// <returns>The error for a quantity the cart refuses.</returns>
    public static DomainError InvalidQuantity(CourseId courseId) =>
        DomainError.For<OrderEntity>(
            nameof(InvalidQuantity), ErrorType.Validation, field: null, ("CourseId", courseId.Value));

    /// <summary>The pending window is empty or already in the past, so the order would expire at once.</summary>
    /// <returns>The error for an expiration date in the past.</returns>
    public static DomainError InvalidExpiration() =>
        DomainError.For<OrderEntity>(nameof(InvalidExpiration), ErrorType.Validation);

    /// <summary>The transition is not allowed from the order's current state: only a pending order can be paid, cancelled or failed.</summary>
    /// <param name="status">The state the transition was attempted from.</param>
    /// <returns>The error for a state change that is not allowed.</returns>
    public static DomainError InvalidTransition(OrderStatus status) =>
        DomainError.For<OrderEntity>(
            nameof(InvalidTransition), ErrorType.Conflict, field: null, ("Status", status));

    /// <summary>The order was already paid and cannot be charged again.</summary>
    /// <returns>The error for an order that is already paid.</returns>
    public static DomainError AlreadyPaid() =>
        DomainError.For<OrderEntity>(nameof(AlreadyPaid), ErrorType.Conflict);

    /// <summary>The order is not found, or does not belong to the account that asked for it.</summary>
    /// <param name="id">The identifier that was looked up.</param>
    /// <returns>The not-found error for the entity.</returns>
    public static DomainError NotFound(OrderId id) =>
        DomainError.For<OrderEntity>(nameof(NotFound), ErrorType.NotFound, field: null, ("Id", id));

    /// <summary>The orders could not be read (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the list could not be read.</returns>
    public static DomainError ListFailed() =>
        DomainError.For<OrderEntity>(nameof(ListFailed), ErrorType.Unexpected);
}
