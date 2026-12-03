using Whyland.Domain.Common.Errors;

using CouponEntity = Whyland.Domain.Model.Commerce.Coupon.Entities.Coupon;

namespace Whyland.Domain.Model.Commerce.Coupon.Errors;

/// <summary>
/// Every failure a coupon can report at checkout (s9.4).
/// </summary>
/// <remarks>
/// The codes are split on purpose: only <see cref="MinimumNotReached"/> tells the customer something
/// they can act on. Every other refusal — unknown, inactive, not started, expired, used up — is
/// reported with <see cref="NotApplicable"/> so the catalog cannot be probed by guessing codes (s13.3).
/// </remarks>
public static class CouponErrors
{
    /// <summary>The code does not exist, is inactive, is outside its window or is used up.</summary>
    public static DomainError NotApplicable() =>
        DomainError.For<CouponEntity>(nameof(NotApplicable), ErrorType.Validation);

    /// <summary>The cart total is below the coupon's minimum order amount (s9.4.8).</summary>
    /// <param name="minimum">The minimum the coupon requires.</param>
    public static DomainError MinimumNotReached(decimal minimum) =>
        DomainError.For<CouponEntity>(
            nameof(MinimumNotReached), ErrorType.Validation, field: null, ("Minimum", minimum));

    /// <summary>The discount would make the payable amount zero or negative (s9.4.10).</summary>
    public static DomainError DiscountTooLarge() =>
        DomainError.For<CouponEntity>(nameof(DiscountTooLarge), ErrorType.Validation);

    /// <summary>The code, its discount or its window is not a valid coupon definition.</summary>
    public static DomainError InvalidDefinition() =>
        DomainError.For<CouponEntity>(nameof(InvalidDefinition), ErrorType.Validation);

    /// <summary>No coupon exists with the given identifier.</summary>
    /// <param name="id">The identifier that was looked up.</param>
    public static DomainError NotFound(CouponId id) =>
        DomainError.For<CouponEntity>(nameof(NotFound), ErrorType.NotFound, field: null, ("Id", id));

    /// <summary>Another coupon already uses the same code.</summary>
    /// <param name="code">The normalized code the operator typed.</param>
    public static DomainError DuplicateCode(string code) =>
        DomainError.For<CouponEntity>(nameof(DuplicateCode), ErrorType.Validation, field: null, ("Code", code));

    /// <summary>The coupon could not be created (persistence failure); masked behind a generic message.</summary>
    public static DomainError CreateFailed() =>
        DomainError.For<CouponEntity>(nameof(CreateFailed), ErrorType.Unexpected);

    /// <summary>The coupon could not be saved (persistence failure); masked behind a generic message.</summary>
    public static DomainError UpdateFailed() =>
        DomainError.For<CouponEntity>(nameof(UpdateFailed), ErrorType.Unexpected);

    /// <summary>The coupon could not be soft-deleted (persistence failure); masked behind a generic message.</summary>
    public static DomainError SoftDeleteFailed() =>
        DomainError.For<CouponEntity>(nameof(SoftDeleteFailed), ErrorType.Unexpected);

    /// <summary>The coupons could not be read (persistence failure); masked behind a generic message.</summary>
    public static DomainError ListFailed() =>
        DomainError.For<CouponEntity>(nameof(ListFailed), ErrorType.Unexpected);

    /// <summary>The deleted coupons list could not be read; masked behind a generic message.</summary>
    public static DomainError TrashListFailed() =>
        DomainError.For<CouponEntity>(nameof(TrashListFailed), ErrorType.Unexpected);

    /// <summary>Another live coupon already uses the code of the trashed coupon being restored.</summary>
    /// <param name="code">The normalized code that clashed.</param>
    public static DomainError RestoreCodeTaken(string code) =>
        DomainError.For<CouponEntity>(nameof(RestoreCodeTaken), ErrorType.Validation, nameof(CouponEntity.Code), ("Code", code));

    /// <summary>The coupon could not be restored from trash (persistence failure); masked behind a generic message.</summary>
    public static DomainError RestoreFailed() =>
        DomainError.For<CouponEntity>(nameof(RestoreFailed), ErrorType.Unexpected);

    /// <summary>Coupons already referenced by orders cannot be physically purged so historical records stay intact (s13.5.2).</summary>
    public static DomainError PurgeUsedCoupon() =>
        DomainError.For<CouponEntity>(nameof(PurgeUsedCoupon), ErrorType.Validation);

    /// <summary>The coupon could not be permanently removed (persistence failure); masked behind a generic message.</summary>
    public static DomainError PurgeFailed() =>
        DomainError.For<CouponEntity>(nameof(PurgeFailed), ErrorType.Unexpected);
}
