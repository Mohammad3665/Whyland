using Whyland.Domain.Common.Errors;

using CouponEntity = Whyland.Domain.Model.Commerce.Coupon.Entities.Coupon;

namespace Whyland.Domain.Model.Commerce.Coupon.Errors;

/// <summary>Every failure a coupon can report at checkout.</summary>
public static class CouponErrors
{
    /// <summary>The code does not exist, is inactive, is outside its window or is used up.</summary>
    /// <returns>The error for a coupon that does not apply.</returns>
    public static DomainError NotApplicable() =>
        DomainError.For<CouponEntity>(nameof(NotApplicable), ErrorType.Validation);

    /// <summary>The cart total is below the coupon's minimum order amount.</summary>
    /// <param name="minimum">The minimum the coupon requires.</param>
    /// <returns>The error for a cart below the coupon minimum.</returns>
    public static DomainError MinimumNotReached(decimal minimum) =>
        DomainError.For<CouponEntity>(
            nameof(MinimumNotReached), ErrorType.Validation, field: null, ("Minimum", minimum));

    /// <summary>The discount would make the payable amount zero or negative.</summary>
    /// <returns>The error for a discount larger than the order.</returns>
    public static DomainError DiscountTooLarge() =>
        DomainError.For<CouponEntity>(nameof(DiscountTooLarge), ErrorType.Validation);

    /// <summary>The code, its discount or its window is not a valid coupon definition.</summary>
    /// <returns>The error for a malformed definition.</returns>
    public static DomainError InvalidDefinition() =>
        DomainError.For<CouponEntity>(nameof(InvalidDefinition), ErrorType.Validation);

    /// <summary>No coupon exists with the given identifier.</summary>
    /// <param name="id">The identifier that was looked up.</param>
    /// <returns>The not-found error for the entity.</returns>
    public static DomainError NotFound(CouponId id) =>
        DomainError.For<CouponEntity>(nameof(NotFound), ErrorType.NotFound, field: null, ("Id", id));

    /// <summary>Another coupon already uses the same code.</summary>
    /// <param name="code">The normalized code the operator typed.</param>
    /// <returns>The error for a code another coupon already uses.</returns>
    public static DomainError DuplicateCode(string code) =>
        DomainError.For<CouponEntity>(nameof(DuplicateCode), ErrorType.Validation, field: null, ("Code", code));

    /// <summary>The coupon could not be created (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be created.</returns>
    public static DomainError CreateFailed() =>
        DomainError.For<CouponEntity>(nameof(CreateFailed), ErrorType.Unexpected);

    /// <summary>The coupon could not be saved (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be updated.</returns>
    public static DomainError UpdateFailed() =>
        DomainError.For<CouponEntity>(nameof(UpdateFailed), ErrorType.Unexpected);

    /// <summary>The coupon could not be soft-deleted (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be soft-deleted.</returns>
    public static DomainError SoftDeleteFailed() =>
        DomainError.For<CouponEntity>(nameof(SoftDeleteFailed), ErrorType.Unexpected);

    /// <summary>The coupons could not be read (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the list could not be read.</returns>
    public static DomainError ListFailed() =>
        DomainError.For<CouponEntity>(nameof(ListFailed), ErrorType.Unexpected);

    /// <summary>The deleted coupons list could not be read; masked behind a generic message.</summary>
    /// <returns>The error saying the trash list could not be read.</returns>
    public static DomainError TrashListFailed() =>
        DomainError.For<CouponEntity>(nameof(TrashListFailed), ErrorType.Unexpected);

    /// <summary>Another live coupon already uses the code of the trashed coupon being restored.</summary>
    /// <param name="code">The normalized code that clashed.</param>
    /// <returns>The error for a code the restore cannot reuse.</returns>
    public static DomainError RestoreCodeTaken(string code) =>
        DomainError.For<CouponEntity>(nameof(RestoreCodeTaken), ErrorType.Validation, nameof(CouponEntity.Code), ("Code", code));

    /// <summary>The coupon could not be restored from trash (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be restored.</returns>
    public static DomainError RestoreFailed() =>
        DomainError.For<CouponEntity>(nameof(RestoreFailed), ErrorType.Unexpected);

    /// <summary>Coupons already referenced by orders cannot be physically purged so historical records stay intact.</summary>
    /// <returns>The error for purging a coupon that was used.</returns>
    public static DomainError PurgeUsedCoupon() =>
        DomainError.For<CouponEntity>(nameof(PurgeUsedCoupon), ErrorType.Validation);

    /// <summary>The coupon could not be permanently removed (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be purged.</returns>
    public static DomainError PurgeFailed() =>
        DomainError.For<CouponEntity>(nameof(PurgeFailed), ErrorType.Unexpected);
}
