using Whyland.Application.Common.Abstractions.Caching;
using Whyland.Domain.Model.Commerce.Cart.Errors;
using Whyland.Shared.Dtos.Commerce.Cart;

namespace Whyland.Application.Features.Commerce.Cart.Queries.GetCart;

/// <summary>
/// Query that returns the signed-in account's cart with the totals the server computed (s13.3).
/// </summary>
/// <param name="UserId">The account that owns the cart; taken from the cookie.</param>
public sealed record GetCartQuery(UserId UserId) : IQuery<CartDto>;

/// <summary>
/// Handles <see cref="GetCartQuery"/> by joining the stored course ids with the current catalog rows.
/// </summary>
/// <remarks>
/// <para>
/// The cart is the only source of the ids, never of the money: prices, course-level discounts and the
/// subtotal are read and computed here, so an old cart cannot show an outdated price (s9.3.3).
/// </para>
/// <para>
/// A line that can no longer be bought — the course was deleted, hidden, taken off sale, or bought in
/// the meantime — is dropped from both the answer and the stored cart, so the user is never offered a
/// checkout that would fail.
/// </para>
/// </remarks>
/// <param name="unitOfWork">Resolves the catalog rows behind the ids.</param>
/// <param name="cartStore">Holds the account's cart.</param>
public sealed class GetCartQueryHandler(IUnitOfWork unitOfWork, ICartStore cartStore)
    : IQueryHandler<GetCartQuery, CartDto>
{
    /// <summary>
    /// Returns the purchasable lines and the subtotal, an empty cart when nothing is stored, or an
    /// error when the store or the catalog cannot be read.
    /// </summary>
    /// <param name="query">The account whose cart is read.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    public async Task<Result<CartDto>> Handle(GetCartQuery query, CancellationToken ct)
    {
        var stored = await cartStore.GetAsync(query.UserId, ct);
        if (stored.IsFailure)
            return stored.Error;

        var cart = stored.Data!;

        if (cart.IsEmpty)
            return EmptyCart();

        var courses = await unitOfWork.CartQueryRepository.GetCoursesAsync(
            query.UserId,
            cart.Items.Select(x => x.CourseId).ToList(),
            ct);

        var byId = courses.ToDictionary(x => x.CourseId);

        var lines = new List<CartItemDto>(cart.Items.Count);
        var dropped = new List<CourseId>();

        foreach (var item in cart.Items)
        {
            if (!byId.TryGetValue(item.CourseId.Value, out var course) || !course.IsPurchasable || course.IsOwned)
            {
                dropped.Add(item.CourseId);
                continue;
            }

            lines.Add(new CartItemDto(
                course.CourseId,
                course.Name,
                course.Slug,
                course.ImageUrl,
                course.InstructorName,
                item.Quantity,
                course.Price,
                course.FinalPrice));
        }

        if (dropped.Count > 0)
        {
            var pruned = await cartStore.UpdateAsync(
                query.UserId,
                current => dropped.Aggregate(current, (running, id) => running.Remove(id)),
                ct);

            if (pruned.IsFailure)
                return CartErrors.StorageFailed();
        }

        return new CartDto(lines, lines.Sum(x => x.FinalPrice ?? 0m), lines.Count);
    }

    /// <summary>The answer for an account with nothing in its cart.</summary>
    private static CartDto EmptyCart() => new([], 0m, 0);
}
