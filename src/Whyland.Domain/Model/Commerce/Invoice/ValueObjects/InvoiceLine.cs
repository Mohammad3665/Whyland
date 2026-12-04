namespace Whyland.Domain.Model.Commerce.Invoice.ValueObjects;

/// <summary>One priced line an invoice is issued from, with the values frozen at issue time.</summary>
/// <remarks>The line is a snapshot: renaming or repricing the course must not change an issued invoice.</remarks>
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
