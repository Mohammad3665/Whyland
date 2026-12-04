using Whyland.Domain.Common.Errors;

namespace Whyland.Domain.Model.Commerce.Cart.Errors;

/// <summary>Every failure the cart flow can report. The cart itself is an entity of its own without database identity, so its codes are namespaced under the fixed prefix <c>Cart</c>.</summary>
public static class CartErrors
{
    /// <summary>The course cannot be bought: it is missing, deleted, hidden or not on sale.</summary>
    /// <param name="id">The course that was asked for.</param>
    /// <returns>The error for a course that cannot be bought.</returns>
    public static DomainError CourseNotPurchasable(CourseId id) =>
        DomainError.For("Cart", nameof(CourseNotPurchasable), ErrorType.Validation, field: null, ("CourseId", id.Value));

    /// <summary>The account already owns the course, so buying it again would grant a second entitlement.</summary>
    /// <param name="id">The course that is already owned.</param>
    /// <returns>The error for a course the account already owns.</returns>
    public static DomainError AlreadyOwned(CourseId id) =>
        DomainError.For("Cart", nameof(AlreadyOwned), ErrorType.Validation, field: null, ("CourseId", id.Value));

    /// <summary>The cart could not be written to its store; the change was not kept.</summary>
    /// <returns>The error saying the file could not be stored.</returns>
    public static DomainError StorageFailed() =>
        DomainError.For("Cart", nameof(StorageFailed), ErrorType.Unexpected);

    /// <summary>The cart could not be read from its store.</summary>
    /// <returns>The error saying the read failed.</returns>
    public static DomainError ReadFailed() =>
        DomainError.For("Cart", nameof(ReadFailed), ErrorType.Unexpected);

    /// <summary>The course totals behind the cart could not be read.</summary>
    /// <returns>The error saying the courses could not be read.</returns>
    public static DomainError ReadCoursesFailed() =>
        DomainError.For("Cart", nameof(ReadCoursesFailed), ErrorType.Unexpected);

    /// <summary>The cart holds nothing, so there is nothing to check out or to discount.</summary>
    /// <returns>The error for an empty value.</returns>
    public static DomainError Empty() =>
        DomainError.For("Cart", nameof(Empty), ErrorType.Validation);
}
