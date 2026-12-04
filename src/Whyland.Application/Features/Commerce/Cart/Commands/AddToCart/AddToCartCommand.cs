using Whyland.Application.Common.Abstractions.Caching;
using Whyland.Domain.Model.Commerce.Cart.Errors;

namespace Whyland.Application.Features.Commerce.Cart.Commands.AddToCart;

/// <summary>Command that puts one course in the signed-in account's cart, as the «افزودن به سبد خرید» button on the course and wishlist pages asks.</summary>
/// <param name="UserId">The account that owns the cart; taken from the cookie, never from the form.</param>
/// <param name="CourseId">The course to add.</param>
/// <param name="Quantity">
/// Seats requested for the course. A course is a one-seat entitlement, so any value is normalized to
/// one instead of being trusted.
/// </param>
public sealed record AddToCartCommand(UserId UserId, CourseId CourseId, int Quantity = 1) : ICommand;

/// <summary>Handles <see cref="AddToCartCommand"/> by checking that the course can still be bought and is not already owned, then adding it to the stored cart.</summary>
/// <param name="unitOfWork">Gives access to the catalog rows and the ownership check.</param>
/// <param name="cartStore">Holds the account's cart.</param>
public sealed class AddToCartCommandHandler(IUnitOfWork unitOfWork, ICartStore cartStore)
    : ICommandHandler<AddToCartCommand>
{
    /// <summary>Adds the course, or returns an error when it cannot be bought, is already owned, or the cart cannot be written.</summary>
    /// <param name="command">The account and the course to add.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result, or the reason the operation failed.</returns>
    public async Task<Result> Handle(AddToCartCommand command, CancellationToken ct)
    {
        var courses = await unitOfWork.CartQueryRepository.GetCoursesAsync(
            command.UserId, [command.CourseId], ct);

        var course = courses.FirstOrDefault();

        if (course is null || !course.IsPurchasable)
            return CartErrors.CourseNotPurchasable(command.CourseId);

        // Buying an owned course would issue a second entitlement for the same pair.
        if (course.IsOwned)
            return CartErrors.AlreadyOwned(command.CourseId);

        var updated = await cartStore.UpdateAsync(
            command.UserId,
            cart => cart.Add(command.CourseId),
            ct);

        return updated.IsFailure ? updated.Error : Result.Success();
    }
}
