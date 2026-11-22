namespace Whyland.Domain.Model.Commerce.Cart;

/// <summary>
/// The signed-in user's temporary basket of courses (s9.3). It is held in Redis, never in PostgreSQL,
/// and holds nothing but the course ids and their quantity: prices, discounts and every total are
/// recomputed by the server each time the cart is read (s9.3.3).
/// </summary>
/// <remarks>
/// The cart is an immutable value: <see cref="Add"/> and <see cref="Remove"/> return a new cart and
/// leave the instance they were called on alone. That is what lets the store apply a change to the
/// stored copy with a compare-and-set, so two clicks in two tabs cannot overwrite each other.
/// </remarks>
public sealed class Cart
{
    /// <summary>
    /// The quantity of one course line. A course is an entitlement, so it is bought once; any
    /// quantity a client sends is normalized to this value instead of being rejected (s9.3.1).
    /// </summary>
    public const int QuantityPerCourse = 1;

    private readonly List<CartItem> _items;

    private Cart(IEnumerable<CartItem> items) => _items = [.. items];

    /// <summary>An empty cart, the state of a user who has not added anything yet.</summary>
    public static Cart Empty => new([]);

    /// <summary>The lines of the cart in the order they were added.</summary>
    public IReadOnlyList<CartItem> Items => _items;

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
            : new Cart([.. _items, new CartItem(courseId, QuantityPerCourse)]);

    /// <summary>Removes the course; removing a course that is not there changes nothing.</summary>
    /// <param name="courseId">The course to remove.</param>
    /// <returns>The cart without the course.</returns>
    public Cart Remove(CourseId courseId)
        => Contains(courseId)
            ? new Cart(_items.Where(x => x.CourseId != courseId))
            : this;

    /// <summary>Whether both carts hold the same lines in the same order, so no write is needed.</summary>
    /// <param name="other">The cart to compare with.</param>
    public bool HasSameItems(Cart other) => _items.SequenceEqual(other._items);
}
