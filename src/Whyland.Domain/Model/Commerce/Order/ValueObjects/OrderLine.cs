namespace Whyland.Domain.Model.Commerce.Order.ValueObjects;

/// <summary>One course line an order is created from, carrying the effective unit price the server computed at checkout time.</summary>
/// <param name="CourseId">The course being bought.</param>
/// <param name="UnitPrice">Effective price of one seat, after the course-level discount.</param>
/// <param name="Quantity">Seats on the line; a course is a one-seat entitlement, so normally one.</param>
public sealed record OrderLine(CourseId CourseId, decimal UnitPrice, int Quantity = 1);
