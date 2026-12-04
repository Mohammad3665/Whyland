namespace Whyland.Domain.Model.Commerce.Cart;

/// <summary>One course line of a <see cref="Cart"/>.</summary>
/// <param name="CourseId">The course the line points at.</param>
/// <param name="Quantity">Number of seats; always one for a course entitlement.</param>
public sealed record CartItem(CourseId CourseId, int Quantity);
