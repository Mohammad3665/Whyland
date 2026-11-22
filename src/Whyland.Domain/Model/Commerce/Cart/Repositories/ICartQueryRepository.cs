using Whyland.Shared.Dtos.Commerce.Cart;

namespace Whyland.Domain.Model.Commerce.Cart.Repositories;

/// <summary>
/// Read side of the cart: resolves the catalog rows behind the stored course ids, because the cart
/// itself keeps nothing but ids (s9.3.1).
/// </summary>
public interface ICartQueryRepository
{
    /// <summary>
    /// Returns one row per requested course that still exists, carrying the current prices, the
    /// visibility and sale flags, and whether the account already owns it (s9.2).
    /// </summary>
    /// <remarks>
    /// Soft-deleted courses are returned too — the caller needs to tell "cannot be bought" from
    /// "never existed" — and the ownership flag is read in this same call, so a handler never has to
    /// issue a second query to know whether a line is redundant.
    /// </remarks>
    /// <param name="userId">The account the cart belongs to.</param>
    /// <param name="courseIds">The courses to resolve.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    Task<IReadOnlyList<CartCourseRowDto>> GetCoursesAsync(
        UserId userId,
        IReadOnlyCollection<CourseId> courseIds,
        CancellationToken ct = default);
}
