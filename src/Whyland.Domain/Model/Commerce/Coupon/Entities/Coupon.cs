
using Whyland.Domain.Common.Errors;
using Whyland.Domain.Model.Commerce.Coupon.Errors;
using Whyland.Shared.Results;
using OrderEntity = Whyland.Domain.Model.Commerce.Order.Entities.Order;

namespace Whyland.Domain.Model.Commerce.Coupon.Entities;

/// <summary>
/// A discount coupon with activation window and usage-limit rules (s5.6).
/// </summary>
public class Coupon : BaseEntity<CouponId>, ISoftDeletable
{
    #region Limits

    // Every column length is declared once on the entity that owns the column, so the
    // EF mapping, the request validators and the domain rules all read the same number.
    // Changing a size means editing one line here.

    /// <summary>Maximum allowed length of <see cref="Code"/>; also the database column size.</summary>
    public const int MaxCodeLength = 50;

    #endregion

    #region Properties

    /// <summary>
    /// The unique code the customer types at checkout.
    /// </summary>
    public string Code { get; private set; } = string.Empty;

    /// <summary>
    /// How the discount is computed (percentage or fixed amount).
    /// </summary>
    public CouponType Type { get; private set; }

    /// <summary>
    /// The discount magnitude: a percentage when <see cref="Type"/> is Percentage,
    /// otherwise a monetary amount.
    /// </summary>
    public decimal Value { get; private set; }

    /// <summary>
    /// Minimum order total required for the coupon to be valid; null means no minimum (s5.6).
    /// </summary>
    public decimal? MinOrderAmount { get; private set; }

    /// <summary>
    /// Maximum number of times the coupon may be used across all orders; null means unlimited (s5.6).
    /// </summary>
    public int? UsageLimit { get; private set; }

    /// <summary>
    /// Number of times the coupon has been used so far.
    /// </summary>
    public int UsedCount { get; private set; }

    /// <summary>
    /// UTC start of the validity window.
    /// </summary>
    public DateTime StartDate { get; private set; }

    /// <summary>
    /// UTC end of the validity window.
    /// </summary>
    public DateTime EndDate { get; private set; }

    /// <summary>
    /// Administrators can disable a coupon without deleting its history.
    /// </summary>
    public bool IsActive { get; private set; } = true;

    /// <summary>
    /// The identifier of the user who performed the soft-delete operation.
    /// </summary>
    public UserId? DeletedBy { get; private set; }

    /// <summary>
    /// Indicates whether the entity has been soft-deleted and must be excluded from ordinary queries.
    /// </summary>
    public bool IsDeleted { get; private set; }

    /// <summary>
    /// The UTC time at which the entity was soft-deleted.
    /// </summary>
    public DateTime? DeletedAt { get; private set; }

    #endregion

    #region Relations

    /// <summary>
    /// The historical orders that used this coupon.
    /// </summary>
    public ICollection<OrderEntity> Orders { get; } = [];

    #endregion

    #region Construction

    /// <summary>
    /// Parameterless constructor required by ORMs (e.g. EF Core).
    /// Not intended for direct use — create coupons through <see cref="Create"/>.
    /// </summary>
    private Coupon() { }

    /// <summary>
    /// Creates a coupon after trimming and normalizing its code (s9.4.14).
    /// </summary>
    /// <param name="code">The code the customer types; trimmed and upper-cased.</param>
    /// <param name="type">Percentage or fixed amount.</param>
    /// <param name="value">Percentage (> 0 and < 100) or fixed money amount.</param>
    /// <param name="minOrderAmount">Minimum cart total, or null for none.</param>
    /// <param name="usageLimit">Maximum uses, or null for unlimited.</param>
    /// <param name="startDateUtc">Start of the validity window (inclusive).</param>
    /// <param name="endDateUtc">End of the validity window (inclusive).</param>
    /// <param name="isActive">Whether the coupon is enabled at all.</param>
    /// <returns>A successful <see cref="Result{T}"/> containing the coupon, or the reason it was refused.</returns>
    public static Result<Coupon> Create(
        string code,
        CouponType type,
        decimal value,
        decimal? minOrderAmount,
        int? usageLimit,
        DateTime startDateUtc,
        DateTime endDateUtc,
        bool isActive = true)
    {
        var normalized = NormalizeCode(code);

        if (ValidateDefinition(normalized, type, value, minOrderAmount, usageLimit, startDateUtc, endDateUtc)
            is { } invalid)
            return invalid;

        return new Coupon
        {
            Id = CouponId.From(Guid.NewGuid()),
            Code = normalized,
            Type = type,
            Value = value,
            MinOrderAmount = minOrderAmount,
            UsageLimit = usageLimit,
            StartDate = startDateUtc,
            EndDate = endDateUtc,
            IsActive = isActive,
            UsedCount = 0,
        };
    }

    /// <summary>
    /// Checks a coupon definition against the rules the aggregate enforces, shared by <see cref="Create"/>
    /// and <see cref="Update"/> so a definition can not be valid on one path and invalid on the other.
    /// </summary>
    /// <param name="normalized">The code after <see cref="NormalizeCode"/>.</param>
    /// <param name="type">Percentage or fixed amount.</param>
    /// <param name="value">Percentage (> 0 and < 100) or fixed money amount.</param>
    /// <param name="minOrderAmount">Minimum cart total, or null for none.</param>
    /// <param name="usageLimit">Maximum uses, or null for unlimited.</param>
    /// <param name="startDateUtc">Start of the validity window.</param>
    /// <param name="endDateUtc">End of the validity window.</param>
    /// <returns>Null when the definition is valid; otherwise the refusal to return.</returns>
    private static DomainError? ValidateDefinition(
        string normalized,
        CouponType type,
        decimal value,
        decimal? minOrderAmount,
        int? usageLimit,
        DateTime startDateUtc,
        DateTime endDateUtc)
    {
        if (normalized.Length == 0 || normalized.Length > MaxCodeLength)
            return CouponErrors.InvalidDefinition();

        if (!Enum.IsDefined(type))
            return CouponErrors.InvalidDefinition();

        if (type is CouponType.Percentage && (value <= 0m || value >= 100m))
            return CouponErrors.InvalidDefinition();

        if (type is CouponType.FixedAmount && value <= 0m)
            return CouponErrors.InvalidDefinition();

        if (minOrderAmount is < 0m)
            return CouponErrors.InvalidDefinition();

        if (usageLimit is <= 0)
            return CouponErrors.InvalidDefinition();

        if (endDateUtc < startDateUtc)
            return CouponErrors.InvalidDefinition();

        return null;
    }

    #endregion

    #region Behaviour

    /// <summary>
    /// Normalizes a typed code: trimmed and upper-cased, so matching ignores case and surrounding
    /// spaces while the stored value stays unique under its case-sensitive index (s9.4.14).
    /// </summary>
    /// <param name="code">The code as the customer typed it.</param>
    public static string NormalizeCode(string? code) =>
        (code ?? string.Empty).Trim().ToUpperInvariant();

    /// <summary>Whether the coupon still has room under its usage limit (s9.4.8).</summary>
    public bool HasUsageLeft => UsageLimit is not { } limit || UsedCount < limit;

    /// <summary>
    /// Whether the coupon is applicable at the given moment for a cart of the given subtotal: it exists,
    /// is enabled, sits inside its window, has usage left and the subtotal reaches its minimum (s9.4.8).
    /// </summary>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="subtotal">The cart subtotal, after course-level discounts.</param>
    public bool IsApplicableAt(DateTime utcNow, decimal subtotal) =>
        !IsDeleted
        && IsActive
        && StartDate <= utcNow
        && utcNow <= EndDate
        && HasUsageLeft
        && (MinOrderAmount is not { } minimum || subtotal >= minimum);

    /// <summary>
    /// Computes the discount this coupon grants on the given subtotal, the one documented rule for the
    /// whole application (s9.4.4, s9.4.9).
    /// </summary>
    /// <remarks>
    /// The result is rounded once, to two decimals, away from zero, and is never larger than the
    /// subtotal, so a discount can not produce a negative payable amount.
    /// </remarks>
    /// <param name="subtotal">The cart subtotal, after course-level discounts.</param>
    public decimal CalculateDiscount(decimal subtotal)
    {
        if (subtotal <= 0m)
            return 0m;

        var discount = Type switch
        {
            CouponType.Percentage => decimal.Round(subtotal * Value / 100m, 2, MidpointRounding.AwayFromZero),
            CouponType.FixedAmount => Value,
            _ => 0m
        };

        return Math.Min(Math.Max(discount, 0m), subtotal);
    }

    /// <summary>
    /// Records one use of the coupon (s9.4.12).
    /// </summary>
    /// <remarks>
    /// The application reserves the use with a conditional update inside the order transaction, so two
    /// simultaneous checkouts can not pass the limit; this method is the in-memory half of the same rule.
    /// </remarks>
    /// <returns>A successful <see cref="Result"/>, or the reason the coupon can not be reserved.</returns>
    public Result Reserve()
    {
        if (!HasUsageLeft)
            return CouponErrors.NotApplicable();

        UsedCount++;
        return Result.Success();
    }

    /// <summary>
    /// Gives one reserved use back, exactly once per released order (s9.4.12); never below zero.
    /// </summary>
    public void ReleaseReservation()
    {
        if (UsedCount > 0)
            UsedCount--;
    }

    /// <summary>
    /// Replaces the coupon definition from the admin edit form (s9.4.14).
    /// </summary>
    /// <remarks>
    /// The usage counter is not editable: it belongs to the orders that consumed the coupon, so an
    /// updated limit can never sit below the uses that already happened.
    /// </remarks>
    /// <param name="code">The new code; trimmed and upper-cased.</param>
    /// <param name="type">Percentage or fixed amount.</param>
    /// <param name="value">Percentage (> 0 and < 100) or fixed money amount.</param>
    /// <param name="minOrderAmount">Minimum cart total, or null for none.</param>
    /// <param name="usageLimit">Maximum uses, or null for unlimited.</param>
    /// <param name="startDateUtc">Start of the validity window.</param>
    /// <param name="endDateUtc">End of the validity window.</param>
    /// <param name="isActive">Whether the coupon is enabled.</param>
    /// <returns>A successful <see cref="Result"/>, or the reason the edit was refused.</returns>
    public Result Update(
        string code,
        CouponType type,
        decimal value,
        decimal? minOrderAmount,
        int? usageLimit,
        DateTime startDateUtc,
        DateTime endDateUtc,
        bool isActive)
    {
        if (IsDeleted)
            return CouponErrors.NotFound(Id);

        var normalized = NormalizeCode(code);

        if (ValidateDefinition(normalized, type, value, minOrderAmount, usageLimit, startDateUtc, endDateUtc)
            is { } invalid)
            return invalid;

        if (usageLimit is { } limit && limit < UsedCount)
            return CouponErrors.InvalidDefinition();

        Code = normalized;
        Type = type;
        Value = value;
        MinOrderAmount = minOrderAmount;
        UsageLimit = usageLimit;
        StartDate = startDateUtc;
        EndDate = endDateUtc;
        IsActive = isActive;

        return Result.Success();
    }

    /// <summary>
    /// Enables or disables the coupon from the admin list without touching its history (s9.4.14).
    /// </summary>
    /// <param name="isActive">The state the operator asked for.</param>
    /// <returns>A successful <see cref="Result"/>, or the reason the change was refused.</returns>
    public Result SetActive(bool isActive)
    {
        if (IsDeleted)
            return CouponErrors.NotFound(Id);

        IsActive = isActive;
        return Result.Success();
    }

    /// <summary>
    /// Soft-deletes the coupon so the orders that used it keep their history (s9.4.14); the deleted row
    /// leaves the unique code index, so the code can be reused.
    /// </summary>
    public void MarkDeleted()
    {
        IsDeleted = true;
        DeletedAt ??= DateTime.UtcNow;
    }

    /// <summary>
    /// Clears the soft-delete markers so the coupon returns to the live panel.
    /// </summary>
    public void Restore()
    {
        IsDeleted = false;
        DeletedAt = null;
        DeletedBy = null;
    }

    #endregion
}
