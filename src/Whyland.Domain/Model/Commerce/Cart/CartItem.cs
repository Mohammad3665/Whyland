namespace Whyland.Domain.Model.Commerce.Cart;

/// <summary>
/// One course line of a <see cref="Cart"/> (s9.3.1).
/// </summary>
/// <remarks>
/// A line is an entitlement to a course, not stock: the same course must never appear twice and the
/// quantity stays one, so the line is identified by the course alone.
/// </remarks>
/// <param name="CourseId">The course the line points at.</param>
/// <param name="Quantity">Number of seats; always one for a course entitlement.</param>
public sealed record CartItem(CourseId CourseId, int Quantity);
