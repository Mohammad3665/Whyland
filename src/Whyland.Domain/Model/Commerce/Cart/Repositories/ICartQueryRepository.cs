using Whyland.Shared.Dtos.Commerce.Cart;

namespace Whyland.Domain.Model.Commerce.Cart.Repositories;

/// <summary>Read side of the cart: resolves the catalog rows behind the stored course ids, because the cart itself keeps nothing but ids.</summary>
public interface ICartQueryRepository
{
    /// <summary>Returns one row per requested course that still exists, carrying the current prices, the visibility and sale flags, and whether the account already owns it.</summary>
    /// <param name="userId">The account the cart belongs to.</param>
    /// <param name="courseIds">The courses to resolve.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The purchasable rows behind the cart's courses.</returns>
    Task<IReadOnlyList<CartCourseRowDto>> GetCoursesAsync(
        UserId userId,
        IReadOnlyCollection<CourseId> courseIds,
        CancellationToken ct = default);
}
