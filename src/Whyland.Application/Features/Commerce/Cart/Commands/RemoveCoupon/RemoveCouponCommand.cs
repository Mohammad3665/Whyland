using Whyland.Application.Common.Abstractions.Caching;

namespace Whyland.Application.Features.Commerce.Cart.Commands.RemoveCoupon;

/// <summary>Command that removes the coupon applied to the account's cart.</summary>
/// <param name="UserId">The account that owns the cart; taken from the cookie.</param>
public sealed record RemoveCouponCommand(UserId UserId) : ICommand;

/// <summary>Handles <see cref="RemoveCouponCommand"/> by clearing the stored code; removing a coupon that is not there changes nothing and still succeeds.</summary>
/// <param name="cartStore">Holds the account's cart.</param>
public sealed class RemoveCouponCommandHandler(ICartStore cartStore)
    : ICommandHandler<RemoveCouponCommand>
{
    /// <summary>Clears the applied code.</summary>
    /// <param name="command">The account whose coupon is removed.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result, or the reason the operation failed.</returns>
    public async Task<Result> Handle(RemoveCouponCommand command, CancellationToken ct)
    {
        var updated = await cartStore.UpdateAsync(
            command.UserId,
            current => current.WithoutCoupon(),
            ct);

        return updated.IsFailure ? updated.Error : Result.Success();
    }
}
