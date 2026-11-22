using Whyland.Application.Common.Abstractions.Caching;

namespace Whyland.Application.Features.Commerce.Cart.Commands.RemoveFromCart;

/// <summary>
/// Command that takes one course out of the signed-in account's cart (s13.3).
/// </summary>
/// <param name="UserId">The account that owns the cart; taken from the cookie.</param>
/// <param name="CourseId">The course to remove.</param>
public sealed record RemoveFromCartCommand(UserId UserId, CourseId CourseId) : ICommand;

/// <summary>
/// Handles <see cref="RemoveFromCartCommand"/> by removing the line from the stored cart.
/// </summary>
/// <remarks>
/// Removal is idempotent: a double click, or a line that another tab already removed, still answers
/// success — the outcome the person asked for is true either way.
/// </remarks>
/// <param name="cartStore">Holds the account's cart.</param>
public sealed class RemoveFromCartCommandHandler(ICartStore cartStore)
    : ICommandHandler<RemoveFromCartCommand>
{
    /// <summary>Removes the course, or reports that the cart could not be written.</summary>
    /// <param name="command">The account and the course to remove.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    public async Task<Result> Handle(RemoveFromCartCommand command, CancellationToken ct)
    {
        var updated = await cartStore.UpdateAsync(
            command.UserId,
            cart => cart.Remove(command.CourseId),
            ct);

        return updated.IsFailure ? updated.Error : Result.Success();
    }
}
