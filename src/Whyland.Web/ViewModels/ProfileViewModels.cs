using Whyland.Application.Features.Profile;
using Whyland.Domain.Model.Identity.UserProfile.Enums;
using Whyland.Shared.Dtos.Identity.Profile;
using Whyland.Shared.Filters;
using Whyland.Web.Common.Formatting;

namespace Whyland.Web.ViewModels;

/// <summary>
/// What every profile page shows about the signed-in account: the identity block of the sidebar and
/// the shared contact values. The account row is read once per request and passed to the page, so the
/// sidebar and the content never disagree.
/// </summary>
public abstract class ProfilePageViewModel
{
    /// <summary>The account behind the cookie, as the profile query returned it.</summary>
    public ProfileAccountDto Account { get; init; } = default!;

    /// <summary>First and last name together, for the sidebar card.</summary>
    public string FullName => $"{Account.FirstName} {Account.LastName}".Trim();

    /// <summary>The public avatar URL, or null when the account has no avatar and the icon is shown.</summary>
    public string? AvatarUrl => ProfileImageStore.ToPublicUrl(Account.Avatar);

    /// <summary>The sign-in number, or the template's dash when the account has none.</summary>
    public string PhoneNumber => string.IsNullOrWhiteSpace(Account.PhoneNumber)
        ? DisplayFormat.Empty
        : Account.PhoneNumber;

    /// <summary>The membership date as a Jalali date.</summary>
    public string JoinedAt => DisplayFormat.Jalali(Account.CreatedAt);

    /// <summary>
    /// The role titles the account holds, taken from the database; the badge next to the name shows
    /// them. An account with no assignment yet falls back to the template's generic label.
    /// </summary>
    public string RoleTitle => string.IsNullOrWhiteSpace(Account.RoleTitles) ? "کاربر" : Account.RoleTitles;
}

/// <summary>The «اطلاعات کاربری» dashboard.</summary>
public sealed class ProfileDashboardViewModel : ProfilePageViewModel;

/// <summary>
/// The edit page: the sidebar of every profile page plus the values the form starts with. The form
/// fields live in <see cref="Form"/> instead of on this page model, so the object the browser posts
/// back carries only what it can actually fill in — the account row is read from the cookie, never
/// bound from the request.
/// </summary>
public sealed class ProfileEditViewModel : ProfilePageViewModel
{
    /// <summary>The values the edit form is rendered with.</summary>
    public ProfileEditFormModel Form { get; init; } = new();
}

/// <summary>
/// The editable fields of the profile, as the form posts them. Every property name matches the
/// <c>name</c> of its input, and the birth date stays the Jalali text the picker writes; the
/// controller is the only place that turns it back into a <see cref="DateOnly"/>.
/// </summary>
public sealed class ProfileEditFormModel
{
    /// <summary>The given name.</summary>
    public string FirstName { get; set; } = string.Empty;

    /// <summary>The family name.</summary>
    public string LastName { get; set; } = string.Empty;

    /// <summary>The e-mail address, or null when the account has none.</summary>
    public string? Email { get; set; }

    /// <summary>The birth date exactly as the Jalali picker writes it; empty means "no date".</summary>
    public string? BirthDate { get; set; }

    /// <summary>The selected gender, or null when the account has not chosen one.</summary>
    public Gender? Gender { get; set; }

    /// <summary>True when the owner asked for the current avatar to be removed.</summary>
    public bool RemoveAvatar { get; set; }

    /// <summary>The newly chosen avatar, when the form carried one.</summary>
    public IFormFile? Avatar { get; set; }
}

/// <summary>The «دوره‌های خریداری شده» list.</summary>
public sealed class ProfileCoursesViewModel : ProfilePageViewModel
{
    /// <summary>One page of the purchased courses, newest first.</summary>
    public PagedResult<ProfileCourseItemDto> Courses { get; init; } = new([], 1, 6, 0);

    /// <summary>The pager under the list; it links back to this action with another page number.</summary>
    public PagerViewModel Pager => new(Courses.Page, Courses.TotalPages, "Courses", "Profile");
}

/// <summary>The «دوره‌های مورد علاقه» list.</summary>
public sealed class ProfileFavoritesViewModel : ProfilePageViewModel
{
    /// <summary>One page of the favorited courses, newest first.</summary>
    public PagedResult<ProfileFavoriteItemDto> Favorites { get; init; } = new([], 1, 6, 0);

    /// <summary>The pager under the list; it links back to this action with another page number.</summary>
    public PagerViewModel Pager => new(Favorites.Page, Favorites.TotalPages, "Favorites", "Profile");
}

/// <summary>
/// What the shared pager under a list needs to draw itself: the page it is on, how many there are and
/// the action that reads another one. It links with a plain <c>?page=</c>, so the pages stay
/// bookmarkable and work without script.
/// </summary>
public sealed class PagerViewModel
{
    /// <summary>Builds a pager for one list.</summary>
    /// <param name="page">The page currently shown.</param>
    /// <param name="totalPages">How many pages the list fills.</param>
    /// <param name="action">The action that renders the list.</param>
    /// <param name="controller">The controller that action belongs to.</param>
    public PagerViewModel(int page, int totalPages, string action, string controller)
    {
        Page = page;
        TotalPages = totalPages;
        Action = action;
        Controller = controller;
    }

    /// <summary>The page currently shown.</summary>
    public int Page { get; }

    /// <summary>How many pages the list fills.</summary>
    public int TotalPages { get; }

    /// <summary>The action that renders the list.</summary>
    public string Action { get; }

    /// <summary>The controller that action belongs to.</summary>
    public string Controller { get; }

    /// <summary>True when there is a page before this one.</summary>
    public bool HasPrevious => Page > 1;

    /// <summary>True when there is a page after this one.</summary>
    public bool HasNext => Page < TotalPages;

    /// <summary>The page links to draw: at most five numbers around the current page.</summary>
    public IReadOnlyList<int> Pages
    {
        get
        {
            var end = Math.Min(TotalPages, Math.Max(Page - 2, 1) + 4);
            var start = Math.Max(1, end - 4);
            return Enumerable.Range(start, Math.Max(0, end - start + 1)).ToList();
        }
    }
}

/// <summary>The «تاریخچه پرداخت‌ها» table.</summary>
public sealed class ProfilePaymentsViewModel : ProfilePageViewModel
{
    /// <summary>The payments of every order the account placed, newest first.</summary>
    public IReadOnlyList<ProfilePaymentItemDto> Payments { get; init; } = [];
}

/// <summary>The «فاکتورها» table.</summary>
public sealed class ProfileInvoicesViewModel : ProfilePageViewModel
{
    /// <summary>The invoices issued for the account, newest first.</summary>
    public IReadOnlyList<ProfileInvoiceItemDto> Invoices { get; init; } = [];
}

/// <summary>The printable single invoice.</summary>
public sealed class ProfileInvoiceViewModel : ProfilePageViewModel
{
    /// <summary>The invoice and the lines it was issued for.</summary>
    public ProfileInvoiceDetailsDto Invoice { get; init; } = default!;
}
