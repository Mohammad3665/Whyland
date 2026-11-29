namespace Whyland.Domain.Model.Commerce.Invoice.ValueObjects;

/// <summary>
/// One priced line an invoice is issued from, with the values frozen at issue time (s10.2).
/// </summary>
/// <remarks>
/// The name is carried as a snapshot too: renaming or repricing the course afterwards must never
/// change an invoice that was already issued (s10.3).
/// </remarks>
/// <param name="CourseId">The invoiced course.</param>
/// <param name="ProductName">Course name at issue time.</param>
/// <param name="Quantity">Seats invoiced on the line.</param>
/// <param name="UnitPrice">Effective price of one seat at issue time.</param>
/// <param name="Discount">Discount applied to this line.</param>
public sealed record InvoiceLine(
    CourseId CourseId,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal Discount = 0m);
