namespace Whyland.Shared.Dtos.Commerce.Admin.Coupons;

/// <summary>
/// One row of the coupon trash: the soft-deleted coupon definition, order usage count and the
/// audit/deletion stamps. Positional parameter order mirrors the SQL select order for Dapper.
/// </summary>
public sealed record CouponTrashItemDto(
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
    DateTime CreatedAt,
    DateTime? DeletedAt,
    long OrderCount,
    string? CreatedByName,
    string? DeletedByName);
