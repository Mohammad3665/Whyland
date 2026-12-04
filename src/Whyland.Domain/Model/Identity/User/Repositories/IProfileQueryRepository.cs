using Whyland.Shared.Dtos.Identity.Profile;
using Whyland.Shared.Filters;

namespace Whyland.Domain.Model.Identity.User.Repositories;

/// <summary>Query-side repository for the signed-in account's own pages: the profile dashboard, the edit form and the four lists under it.</summary>
public interface IProfileQueryRepository
{
    /// <summary>Returns the account row behind the profile pages, with the counts the dashboard shows, or null when the account no longer exists.</summary>
    /// <param name="userId">The signed-in account.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    Task<ProfileAccountDto?> GetAccountAsync(UserId userId, CancellationToken ct = default);

    /// <summary>Returns one page of the courses the account owns, newest purchase first.</summary>
    /// <param name="userId">The signed-in account.</param>
    /// <param name="page">The one-based page to read.</param>
    /// <param name="pageSize">How many rows one page holds.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>One page of the account's courses, newest purchase first.</returns>
    Task<PagedResult<ProfileCourseItemDto>> GetCoursesAsync(
        UserId userId,
        int page,
        int pageSize,
        CancellationToken ct = default);

    /// <summary>Returns one page of the courses the account marked as a favorite, newest first.</summary>
    /// <param name="userId">The signed-in account.</param>
    /// <param name="page">The one-based page to read.</param>
    /// <param name="pageSize">How many rows one page holds.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>One page of the account's favorite courses, newest first.</returns>
    Task<PagedResult<ProfileFavoriteItemDto>> GetFavoritesAsync(
        UserId userId,
        int page,
        int pageSize,
        CancellationToken ct = default);

    /// <summary>Returns the account's payments, newest first.</summary>
    /// <param name="userId">The signed-in account.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The account's payment attempts.</returns>
    Task<IReadOnlyList<ProfilePaymentItemDto>> GetPaymentsAsync(UserId userId, CancellationToken ct = default);

    /// <summary>Returns the account's invoices, newest first.</summary>
    /// <param name="userId">The signed-in account.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The account's invoices.</returns>
    Task<IReadOnlyList<ProfileInvoiceItemDto>> GetInvoicesAsync(UserId userId, CancellationToken ct = default);

    /// <summary>Returns one invoice with its lines, or null when it does not exist or belongs to someone else. The account id is part of the condition, so a guessed identifier reads nothing.</summary>
    /// <param name="userId">The signed-in account.</param>
    /// <param name="invoiceId">The invoice to read.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    Task<ProfileInvoiceDetailsDto?> GetInvoiceAsync(
        UserId userId,
        InvoiceId invoiceId,
        CancellationToken ct = default);
}
