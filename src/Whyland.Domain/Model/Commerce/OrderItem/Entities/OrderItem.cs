using Whyland.Domain.Model.Commerce.Order.ValueObjects;
using Whyland.Shared.Results;
using OrderEntity = Whyland.Domain.Model.Commerce.Order.Entities.Order;

namespace Whyland.Domain.Model.Commerce.OrderItem.Entities;

/// <summary>
/// A single purchased course line inside an <see cref="OrderEntity"/>, holding the price snapshot.
/// </summary>
public class OrderItem : BaseEntity<OrderItemId>
{
    #region Properties

    /// <summary>
    /// The order this line belongs to.
    /// </summary>
    public OrderId OrderId { get; private set; }

    /// <summary>
    /// The purchased course.
    /// </summary>
    public CourseId CourseId { get; private set; }

    /// <summary>
    /// Number of courses purchased on this line (usually 1 for single-seat courses).
    /// </summary>
    public int Quantity { get; private set; }

    /// <summary>
    /// Price of a single course at purchase time.
    /// </summary>
    public decimal UnitPrice { get; private set; }

    /// <summary>
    /// Line total: <see cref="UnitPrice"/> × <see cref="Quantity"/>.
    /// </summary>
    public decimal TotalPrice { get; private set; }

    #endregion

    #region Relations

    /// <summary>
    /// The parent order.
    /// </summary>
    public OrderEntity Order { get; private set; } = null!;

    /// <summary>
    /// The purchased course.
    /// </summary>
    public Course Course { get; private set; } = null!;

    #endregion

    #region Construction

    /// <summary>
    /// Parameterless constructor required by ORMs (e.g. EF Core).
    /// </summary>
    private OrderItem() { }

    /// <summary>
    /// Builds the line and freezes the price it was bought at (s9.5.3).
    /// </summary>
    /// <param name="orderId">The order the line belongs to.</param>
    /// <param name="courseId">The purchased course.</param>
    /// <param name="unitPrice">Effective price of one seat at purchase time.</param>
    /// <param name="quantity">Seats on the line.</param>
    public static OrderItem Create(OrderId orderId, CourseId courseId, decimal unitPrice, int quantity = 1) =>
        new()
        {
            OrderId = orderId,
            CourseId = courseId,
            Quantity = quantity,
            UnitPrice = unitPrice,
            TotalPrice = unitPrice * quantity,
        };

    #endregion
}
