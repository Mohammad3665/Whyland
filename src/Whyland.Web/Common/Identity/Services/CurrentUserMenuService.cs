using Whyland.Application.Common.Abstractions.UnitOfWork;
using Whyland.Application.Features.Profile;
using Whyland.Domain.Model.Identity.User.Identifiers;

namespace Whyland.Web.Common.Identity.Services;

/// <summary>Reads what both headers show about the signed-in account — name, phone and avatar come from the database, the panel entry comes from the permission claims of the cookie.</summary>
/// <param name="unitOfWork">Provides the account read.</param>
public sealed class CurrentUserMenuService(IUnitOfWork unitOfWork)
{
    /// <summary>Builds the menu of the given principal, or null when there is nothing to show.</summary>
    /// <param name="user">The principal of the current request.</param>
    /// <param name="ct">A token to cancel the read.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    public async Task<CurrentUserMenu?> GetAsync(ClaimsPrincipal user, CancellationToken ct = default)
    {
        if (!Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var rawUserId))
            return null;

        var userId = UserId.From(rawUserId);

        var account = await unitOfWork.UserQueryRepository.GetMenuAsync(userId, ct);
        if (account is null)
            return null;

        var answeredTickets = await unitOfWork.TicketQueryRepository.CountAwaitingCustomerAsync(userId, ct);

        // The same key the area policy is pinned to: showing the entry when the gate would refuse it
        // is worse than hiding it, so the rule lives here once rather than in each markup.
        return new CurrentUserMenu(
            FullName: $"{account.FirstName} {account.LastName}".Trim(),
            PhoneNumber: account.PhoneNumber,
            // The column stores a path inside the storage root; the menu needs the URL it is served at.
            AvatarUrl: ProfileImageStore.ToPublicUrl(account.Avatar),
            CanOpenAdminPanel: user.HasClaim(CustomClaimTypes.Permissions, Permissions.Dashboard.View),
            AnsweredTicketCount: answeredTickets);
    }
}

/// <summary>The signed-in account as a user menu renders it.</summary>
/// <param name="FullName">First and last name together, as the account stores them.</param>
/// <param name="PhoneNumber">The number the account signs in with; null when it has none.</param>
/// <param name="AvatarUrl">Avatar path/URL; null means the menu shows the fallback icon.</param>
/// <param name="CanOpenAdminPanel">True when the cookie carries the key the admin area requires.</param>
/// <param name="AnsweredTicketCount">Count of support tickets currently answered by staff and awaiting customer review.</param>
public sealed record CurrentUserMenu(
    string FullName,
    string? PhoneNumber,
    string? AvatarUrl,
    bool CanOpenAdminPanel,
    int AnsweredTicketCount = 0);
