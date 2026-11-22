using Whyland.Application.Common.Abstractions.Caching;

namespace Whyland.Application.Features.Commerce.Cart.Commands.ClearCart;

/// <summary>
/// Command that empties the signed-in account's cart (s13.3).
/// </summary>
/// <param name="UserId">The account that owns the cart; taken from the cookie.</param>
public sealed record ClearCartCommand(UserId UserId) : ICommand;

/// <summary>
/// Handles <see cref="ClearCartCommand"/> by dropping the stored cart of the account.
/// </summary>
/// <param name="cartStore">Holds the account's cart.</param>
public sealed class ClearCartCommandHandler(ICartStore cartStore) : ICommandHandler<ClearCartCommand>
{
    /// <summary>Drops the cart, or reports that the store refused the removal.</summary>
    /// <param name="command">The account whose cart is cleared.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    public Task<Result> Handle(ClearCartCommand command, CancellationToken ct)
        => cartStore.ClearAsync(command.UserId, ct);
}
