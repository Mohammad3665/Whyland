using Whyland.Shared.Dtos.Commerce.Cart;

namespace Whyland.Web.ViewModels;

/// <summary>
/// The «سبد خرید» page: the lines and totals the application layer computed, ready to render.
/// </summary>
public sealed class CartViewModel
{
    /// <summary>The cart as the query returned it; an empty cart when the basket holds nothing.</summary>
    public CartDto Cart { get; init; } = new([], 0m, 0);
}
