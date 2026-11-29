namespace Whyland.Shared.Dtos.Commerce.Admin.Coupons;

/// <summary>
/// One row of the admin coupon table, and at the same time everything the edit form shows: the coupon
/// definition plus the usage counter and the derived state, so opening the modal needs no second call.
/// </summary>
/// <param name="Id">The coupon identifier.</param>
/// <param name="Code">The normalized code the customer types.</param>
/// <param name="Type">Stored numeric value of <c>CouponType</c> (0 = percentage, 1 = fixed amount).</param>
/// <param name="Value">The percentage or the fixed money amount.</param>
/// <param name="MinOrderAmount">The minimum cart total, or null for none.</param>
/// <param name="UsageLimit">The maximum number of uses, or null for unlimited.</param>
/// <param name="UsedCount">How many uses have been reserved so far.</param>
/// <param name="StartDate">UTC start of the validity window.</param>
/// <param name="EndDate">UTC end of the validity window.</param>
/// <param name="IsActive">Whether the coupon is enabled at all.</param>
/// <param name="Status">
/// The derived state the list filters on: <c>Active</c>, <c>Scheduled</c>, <c>Expired</c>,
/// <c>Exhausted</c> or <c>Inactive</c>. Computed by the database from the same clock the checkout reads,
/// so the badge never disagrees with what a customer gets.
/// </param>
/// <param name="CreatedAt">UTC creation timestamp.</param>
public sealed record CouponListItemDto(
    Guid Id,
    string Code,
    int Type,
    decimal Value,
    decimal? MinOrderAmount,
    int? UsageLimit,
    int UsedCount,
    DateTime StartDate,
    DateTime EndDate,
    bool IsActive,
    string Status,
    DateTime CreatedAt);
