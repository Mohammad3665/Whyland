namespace Whyland.Domain.Model.Commerce.Cart;

/// <summary>
/// The signed-in user's temporary basket of courses (s9.3). It is held in Redis, never in PostgreSQL,
/// and holds nothing but the course ids and their quantity: prices, discounts and every total are
/// recomputed by the server each time the cart is read (s9.3.3).
/// </summary>
/// <remarks>
/// <para>
/// The cart is an immutable value: <see cref="Add"/> and <see cref="Remove"/> return a new cart and
/// leave the instance they were called on alone. That is what lets the store apply a change to the
/// stored copy with a compare-and-set, so two clicks in two tabs cannot overwrite each other.
/// </para>
/// <para>
/// At most one coupon code is carried (s9.3.3), and only the code: the discount it grants is recomputed
/// from the catalog on every read, so a stored amount can never go stale or be trusted from the browser.
/// </para>
/// </remarks>
public sealed class Cart
{
    /// <summary>
    /// The quantity of one course line. A course is an entitlement, so it is bought once; any
    /// quantity a client sends is normalized to this value instead of being rejected (s9.3.1).
    /// </summary>
    public const int QuantityPerCourse = 1;

    private readonly List<CartItem> _items;

    private Cart(IEnumerable<CartItem> items, string? couponCode)
    {
        _items = [.. items];
        CouponCode = couponCode;
    }

    /// <summary>An empty cart, the state of a user who has not added anything yet.</summary>
    public static Cart Empty => new([], null);

    /// <summary>The lines of the cart in the order they were added.</summary>
    public IReadOnlyList<CartItem> Items => _items;

    /// <summary>The code of the coupon applied to the cart, or null when none is applied (s9.3.3).</summary>
    public string? CouponCode { get; }

    /// <summary>True when the cart holds no course.</summary>
    public bool IsEmpty => _items.Count == 0;

    /// <summary>Whether the course is already in the cart.</summary>
    /// <param name="courseId">The course to look for.</param>
    public bool Contains(CourseId courseId) => _items.Any(x => x.CourseId == courseId);

    /// <summary>
    /// Adds the course, or returns an equal cart when it is already there. The position of an existing
    /// line is kept, so a repeated click never reorders the basket.
    /// </summary>
    /// <param name="courseId">The course to add.</param>
    /// <returns>The cart with the course on it.</returns>
    public Cart Add(CourseId courseId)
        => Contains(courseId)
            ? this
            : new Cart([.. _items, new CartItem(courseId, QuantityPerCourse)], CouponCode);

    /// <summary>Removes the course; removing a course that is not there changes nothing.</summary>
    /// <param name="courseId">The course to remove.</param>
    /// <returns>The cart without the course.</returns>
    public Cart Remove(CourseId courseId)
        => Contains(courseId)
            ? new Cart(_items.Where(x => x.CourseId != courseId), CouponCode)
            : this;

    /// <summary>
    /// Applies one coupon code, replacing any code that was applied before (s9.3.3).
    /// </summary>
    /// <param name="code">The code, already trimmed and upper-cased by the handler.</param>
    public Cart WithCoupon(string code) => new(_items, code);

    /// <summary>Removes the applied coupon, as the «حذف کد تخفیف» action asks.</summary>
    public Cart WithoutCoupon() => CouponCode is null ? this : new(_items, null);

    /// <summary>
    /// Whether both carts hold the same lines in the same order and the same coupon, so no write is needed.
    /// </summary>
    /// <param name="other">The cart to compare with.</param>
    public bool IsEquivalentTo(Cart other) =>
        string.Equals(CouponCode, other.CouponCode, StringComparison.Ordinal)
        && _items.SequenceEqual(other._items);
}
