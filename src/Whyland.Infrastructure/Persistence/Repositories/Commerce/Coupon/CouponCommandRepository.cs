using Whyland.Domain.Model.Commerce.Coupon.Repositories;
using CouponEntity = Whyland.Domain.Model.Commerce.Coupon.Entities.Coupon;

namespace Whyland.Infrastructure.Persistence.Repositories.Commerce.Coupon;

/// <summary>
/// The coupon repository: reads are untracked, and the usage counter moves only through the two
/// conditional statements below (s9.4.12).
/// </summary>
/// <remarks>
/// The reads are deliberately untracked. A checkout reads the coupon to price it, then reserves the use
/// with SQL; if the entity were tracked, a later save could write the stale counter back and undo the
/// reservation.
/// </remarks>
public sealed class CouponCommandRepository(WhylandDbContext context) : ICouponCommandRepository
{
    /// <inheritdoc />
    public Task<CouponEntity?> GetByCodeAsync(string normalizedCode, CancellationToken ct = default) =>
        context.Coupons
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Code == normalizedCode, ct);

    /// <inheritdoc />
    public Task<CouponEntity?> GetByIdAsync(CouponId id, CancellationToken ct = default) =>
        context.Coupons
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, ct);

    /// <inheritdoc />
    /// <remarks>
    /// One statement, so two simultaneous checkouts serialize on the row and only the one that still
    /// finds room increments the counter. The affected-row count is the answer: zero means used up.
    /// </remarks>
    public async Task<bool> TryReserveAsync(CouponId id, CancellationToken ct = default) =>
        await context.Coupons
            // The reservation belongs to the checkout that priced the coupon, so the soft-delete
            // filter is bypassed and the usage rules alone decide.
            .IgnoreQueryFilters()
            .Where(x => x.Id == id
                        && (x.UsageLimit == null || x.UsedCount < x.UsageLimit))
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(x => x.UsedCount, x => x.UsedCount + 1),
                ct) == 1;

    /// <inheritdoc />
    /// <remarks>
    /// Guarded by <c>"UsedCount" &gt; 0</c>, so releasing an order twice — or releasing one that never
    /// reserved — cannot push the counter below zero.
    /// </remarks>
    public async Task<bool> ReleaseAsync(CouponId id, CancellationToken ct = default) =>
        await context.Coupons
            // A coupon can be soft-deleted after an order took it, and that order still has to give
            // its use back, so the filter is bypassed here as well.
            .IgnoreQueryFilters()
            .Where(x => x.Id == id && x.UsedCount > 0)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(x => x.UsedCount, x => x.UsedCount - 1),
                ct) == 1;

    /// <inheritdoc />
    public async Task AddAsync(CouponEntity coupon, CancellationToken ct = default) =>
        await context.Coupons.AddAsync(coupon, ct);

    /// <inheritdoc />
    /// <remarks>
    /// Tracked on purpose — this is the read an admin edit and a soft delete start from — while the reads
    /// above stay untracked so a checkout cannot write a stale usage counter back.
    /// </remarks>
    public Task<CouponEntity?> GetForUpdateAsync(CouponId id, CancellationToken ct = default) =>
        context.Coupons.FirstOrDefaultAsync(x => x.Id == id, ct);

    /// <inheritdoc />
    public Task<bool> CodeExistsAsync(
        string normalizedCode,
        CouponId? exceptId = null,
        CancellationToken ct = default) =>
        context.Coupons.AnyAsync(
            x => x.Code == normalizedCode
                 && (exceptId == null || x.Id != exceptId.Value),
            ct);

    /// <inheritdoc />
    public void Update(CouponEntity coupon) => context.Coupons.Update(coupon);

    /// <inheritdoc />
    public void SoftDelete(CouponEntity coupon) => coupon.MarkDeleted();

    /// <inheritdoc />
    public Task<CouponEntity?> GetDeletedByIdAsync(CouponId id, CancellationToken ct = default) =>
        context.Coupons
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.Id == id && x.IsDeleted, ct);

    /// <inheritdoc />
    public Task<bool> HasOrdersAsync(CouponId id, CancellationToken ct = default) =>
        context.Orders
            .IgnoreQueryFilters()
            .AnyAsync(o => o.CouponId == id, ct);

    /// <inheritdoc />
    public void Restore(CouponEntity coupon) => coupon.Restore();

    /// <inheritdoc />
    public void Purge(CouponEntity coupon) => context.Coupons.Remove(coupon);
}
