using Whyland.Domain.Model.Commerce.Coupon.Entities;
using Whyland.Domain.Model.Commerce.Invoice.Entities;
using Whyland.Domain.Model.Commerce.InvoiceItem.Entities;
using Whyland.Domain.Model.Commerce.Order.Entities;
using Whyland.Domain.Model.Commerce.OrderItem.Entities;
using Whyland.Domain.Model.Commerce.Payment.Entities;

namespace Whyland.Domain.Model.Learning.UserCourse.Entities;

/// <summary>
/// The purchase record granting a user permanent access to a course (s4.9). Created only
/// after a successful payment; it is the proof of ownership used by the student classroom.
/// </summary>
public class UserCourse
{
    #region Properties

    /// <summary>
    /// The user who purchased the course.
    /// </summary>
    public UserId UserId { get; private set; }

    /// <summary>
    /// The purchased course.
    /// </summary>
    public CourseId CourseId { get; private set; }

    /// <summary>
    /// The order from which the purchase originated, for bookkeeping and refunds.
    /// </summary>
    public OrderId OrderId { get; private set; }

    /// <summary>
    /// UTC time of the successful purchase.
    /// </summary>
    public DateTime PurchasedAt { get; private set; }

    #endregion

    #region Relations

    /// <summary>
    /// The owning user.
    /// </summary>
    public User User { get; private set; } = null!;

    /// <summary>
    /// The purchased course.
    /// </summary>
    public Course Course { get; private set; } = null!;

    /// <summary>
    /// The originating order.
    /// </summary>
    public Order Order { get; private set; } = null!;

    #endregion

    #region Construction

    /// <summary>
    /// Parameterless constructor required by ORMs (e.g. EF Core).
    /// </summary>
    private UserCourse() { }

    /// <summary>
    /// Grants access to one course of a settled order (s9.1).
    /// </summary>
    /// <remarks>
    /// The pair (user, course) is the key of the table, so a second grant for the same course cannot
    /// exist; the settlement step still checks ownership first so a repeated callback does not reach
    /// the database with a duplicate insert (s9.2, s9.10).
    /// </remarks>
    /// <param name="userId">The account receiving access.</param>
    /// <param name="courseId">The purchased course.</param>
    /// <param name="orderId">The order that was paid.</param>
    /// <param name="purchasedAtUtc">The UTC time of the confirmed payment.</param>
    public static UserCourse Grant(UserId userId, CourseId courseId, OrderId orderId, DateTime purchasedAtUtc) =>
        new()
        {
            UserId = userId,
            CourseId = courseId,
            OrderId = orderId,
            PurchasedAt = purchasedAtUtc,
        };

    #endregion
}
