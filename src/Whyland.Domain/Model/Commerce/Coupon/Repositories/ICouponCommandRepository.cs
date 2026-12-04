using CouponEntity = Whyland.Domain.Model.Commerce.Coupon.Entities.Coupon;

namespace Whyland.Domain.Model.Commerce.Coupon.Repositories;

/// <summary>Command-side repository for the <c>Coupon</c> aggregate.</summary>
/// <remarks>Usage is reserved and released with conditional updates, so two checkouts cannot pass the limit.</remarks>
public interface ICouponCommandRepository
{
    /// <summary>Returns the tracked coupon with the given normalized code, or null when none matches.</summary>
    /// <param name="normalizedCode">The code after <c>Coupon.NormalizeCode</c>.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    Task<CouponEntity?> GetByCodeAsync(string normalizedCode, CancellationToken ct = default);

    /// <summary>Returns the tracked coupon, or null when it does not exist.</summary>
    /// <param name="id">The coupon identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    Task<CouponEntity?> GetByIdAsync(CouponId id, CancellationToken ct = default);

    /// <summary>Reserves one use atomically: increments <c>UsedCount</c> only when it is below the limit.</summary>
    /// <param name="id">The coupon to reserve.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when the use was reserved; false when the coupon is used up or gone.</returns>
    Task<bool> TryReserveAsync(CouponId id, CancellationToken ct = default);

    /// <summary>Gives one reserved use back, only when the counter is above zero, so releasing twice is harmless.</summary>
    /// <param name="id">The coupon whose reservation is released.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when a use was released; false when there was nothing to release.</returns>
    Task<bool> ReleaseAsync(CouponId id, CancellationToken ct = default);

    /// <summary>Stages a new coupon; persisted on SaveAsync.</summary>
    /// <param name="coupon">The coupon to add.</param>
    /// <param name="ct">Cancellation token.</param>
    Task AddAsync(CouponEntity coupon, CancellationToken ct = default);

    /// <summary>Returns the coupon as a tracked row, so an admin edit or a soft delete reaches the database on <c>SaveAsync</c>.</summary>
    /// <param name="id">The coupon identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    Task<CouponEntity?> GetForUpdateAsync(CouponId id, CancellationToken ct = default);

    /// <summary>Whether a live coupon already uses the given code. The coupon being edited is excluded, so saving a form without changing its code is not reported as a duplicate.</summary>
    /// <param name="normalizedCode">The code after <c>Coupon.NormalizeCode</c>.</param>
    /// <param name="exceptId">The coupon allowed to hold this code, or null for a new one.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when a live coupon already uses the code.</returns>
    Task<bool> CodeExistsAsync(
        string normalizedCode,
        CouponId? exceptId = null,
        CancellationToken ct = default);

    /// <summary>Marks the tracked coupon for an update; persisted on SaveAsync.</summary>
    /// <param name="coupon">The coupon to update.</param>
    void Update(CouponEntity coupon);

    /// <summary>Stages a soft delete on the tracked coupon; persisted on SaveAsync.</summary>
    /// <param name="coupon">The coupon to remove from the panel.</param>
    void SoftDelete(CouponEntity coupon);

    /// <summary>Returns one soft-deleted coupon (tracked), lifting the global soft-delete filter.</summary>
    /// <param name="id">The coupon identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    Task<CouponEntity?> GetDeletedByIdAsync(CouponId id, CancellationToken ct = default);

    /// <summary>Checks whether any order (including archived ones) still references this coupon.</summary>
    /// <param name="id">The coupon identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when any order still references the coupon.</returns>
    Task<bool> HasOrdersAsync(CouponId id, CancellationToken ct = default);

    /// <summary>Clears the coupon's deletion marker so it returns to the active list.</summary>
    /// <param name="coupon">The coupon to restore.</param>
    void Restore(CouponEntity coupon);

    /// <summary>Marks the coupon for permanent removal from the database; persisted on SaveAsync.</summary>
    /// <param name="coupon">The coupon to purge.</param>
    void Purge(CouponEntity coupon);
}
