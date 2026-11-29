using Whyland.Shared.Enums;

namespace Whyland.Shared.Dtos.Commerce.Cart;

/// <summary>
/// The cart as the page and the checkout summary render it: the lines in the order they were added and
/// the totals the server computed from them, never a number the browser supplied (s9.3.3).
/// </summary>
/// <param name="Items">The purchasable lines of the cart.</param>
/// <param name="Subtotal">Sum of the line totals after the course-level discounts (s9.4).</param>
/// <param name="Count">How many courses the cart holds.</param>
/// <param name="CouponCode">The applied coupon code, or null when none is applied.</param>
/// <param name="CouponDiscount">The discount the coupon grants today; 0 without a valid coupon.</param>
/// <param name="TotalAmount">The payable amount: subtotal minus the coupon discount.</param>
public sealed record CartDto(
    IReadOnlyList<CartItemDto> Items,
    decimal Subtotal,
    int Count,
    string? CouponCode = null,
    decimal CouponDiscount = 0m,
    decimal TotalAmount = 0m);

/// <summary>One cart line with the course data and prices the server resolved.</summary>
/// <param name="CourseId">Identifier of the course.</param>
/// <param name="Name">Course title.</param>
/// <param name="Slug">Public slug, used for the link back to the course.</param>
/// <param name="ImageUrl">Cover image URL, or null when the course has none.</param>
/// <param name="InstructorName">Instructors as one cell, or null when none is assigned.</param>
/// <param name="Quantity">Seats on the line; always one for a course.</param>
/// <param name="Price">List price, or null for a free course.</param>
/// <param name="FinalPrice">Price after the course-level discount, or null for a free course.</param>
public sealed record CartItemDto(
    long CourseId,
    string Name,
    string Slug,
    string? ImageUrl,
    string? InstructorName,
    int Quantity,
    decimal? Price,
    decimal? FinalPrice);

/// <summary>
/// One course row the cart flow reads from the catalog to decide whether a line can be bought and to
/// price it. The purchasability and ownership flags are computed by the repository, so the handlers
/// apply one rule instead of reassembling it.
/// </summary>
/// <param name="CourseId">Identifier of the course.</param>
/// <param name="Name">Course title.</param>
/// <param name="Slug">Public slug.</param>
/// <param name="Price">List price, or null for a free course.</param>
/// <param name="IsSaleActive">Whether the course can currently be purchased.</param>
/// <param name="IsDeleted">Whether the course is soft-deleted.</param>
/// <param name="DisplayStatusValue">Stored numeric value of the visibility status.</param>
/// <param name="ImageUrl">Cover image URL, or null when the course has none.</param>
/// <param name="FinalPrice">Price after the active discount, or null for a free course.</param>
/// <param name="InstructorName">Instructors as one cell, or null when none is assigned.</param>
public sealed record CartCourseRowDto(
    long CourseId,
    string Name,
    string Slug,
    decimal? Price,
    bool IsSaleActive,
    bool IsDeleted,
    int DisplayStatusValue,
    string? ImageUrl,
    decimal? FinalPrice,
    string? InstructorName)
{
    /// <summary>Whether the account already owns the course (s9.2). Set by the repository.</summary>
    public bool IsOwned { get; init; }

    /// <summary>Whether the course is visible, on sale and not deleted, so it may enter a cart.</summary>
    public bool IsPurchasable =>
        !IsDeleted
        && IsSaleActive
        && DisplayStatusValue == (int)DisplayStatus.Published;

    /// <summary>Whether the course costs nothing; a free line adds nothing to the subtotal (s9.4).</summary>
    public bool IsFree => Price is null;
}
