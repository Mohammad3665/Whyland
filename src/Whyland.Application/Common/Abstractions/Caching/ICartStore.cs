using Whyland.Domain.Model.Commerce.Cart;

namespace Whyland.Application.Common.Abstractions.Caching;

/// <summary>
/// Persistence of one account's cart, keyed by that account alone (s9.3.2).
/// </summary>
/// <remarks>
/// <para>
/// This is not the cache port: a cart is the only copy of what the user put in it, so a failed write is
/// reported as a failure instead of being swallowed. Redis is still the store; losing it means an empty
/// cart, not a lost order.
/// </para>
/// <para>
/// A change goes through <see cref="UpdateAsync"/>, which reads, mutates and writes under a
/// compare-and-set, so two concurrent requests cannot drop each other's line.
/// </para>
/// </remarks>
public interface ICartStore
{
    /// <summary>Reads the account's cart, or an empty cart when nothing is stored yet.</summary>
    /// <param name="userId">The account whose cart is read.</param>
    /// <param name="ct">A token to cancel the round trip.</param>
    Task<Result<Cart>> GetAsync(UserId userId, CancellationToken ct = default);

    /// <summary>
    /// Applies <paramref name="mutate"/> to the stored cart and saves the result atomically, retrying
    /// when another request changed the cart in between.
    /// </summary>
    /// <param name="userId">The account whose cart is changed.</param>
    /// <param name="mutate">A pure change from the stored cart to the cart that should be saved.</param>
    /// <param name="ct">A token to cancel the round trip.</param>
    /// <returns>The saved cart, or the failure the change or the store reported.</returns>
    Task<Result<Cart>> UpdateAsync(
        UserId userId,
        Func<Cart, Cart> mutate,
        CancellationToken ct = default);

    /// <summary>Removes the cart, as a successful purchase or the clear button asks.</summary>
    /// <param name="userId">The account whose cart is removed.</param>
    /// <param name="ct">A token to cancel the round trip.</param>
    Task<Result> ClearAsync(UserId userId, CancellationToken ct = default);
}
