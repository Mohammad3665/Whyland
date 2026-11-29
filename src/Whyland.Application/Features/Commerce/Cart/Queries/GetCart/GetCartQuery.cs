using Whyland.Shared.Dtos.Commerce.Cart;

namespace Whyland.Application.Features.Commerce.Cart.Queries.GetCart;

/// <summary>
/// Query that returns the signed-in account's cart with the totals the server computed (s13.3).
/// </summary>
/// <param name="UserId">The account that owns the cart; taken from the cookie.</param>
public sealed record GetCartQuery(UserId UserId) : IQuery<CartDto>;
