using Whyland.Application.Features.Profile;
using Whyland.Application.Features.Profile.Commands.RemoveFavorite;
using Whyland.Application.Features.Profile.Commands.UpdateProfile;
using Whyland.Application.Features.Profile.Queries.GetAccount;
using Whyland.Application.Features.Profile.Queries.GetCourses;
using Whyland.Application.Features.Profile.Queries.GetFavorites;
using Whyland.Application.Features.Profile.Queries.GetInvoice;
using Whyland.Application.Features.Profile.Queries.GetInvoicePdf;
using Whyland.Application.Features.Profile.Queries.GetInvoices;
using Whyland.Application.Features.Profile.Queries.GetPayments;
using Whyland.Application.Features.Support;
using Whyland.Application.Features.Support.Tickets.Commands.AddCustomerReply;
using Whyland.Application.Features.Support.Tickets.Commands.CloseMyTicket;
using Whyland.Application.Features.Support.Tickets.Commands.CreateTicket;
using Whyland.Application.Features.Support.Tickets.Queries.GetDepartmentOptions;
using Whyland.Application.Features.Support.Tickets.Queries.GetMyTicketDetails;
using Whyland.Application.Features.Support.Tickets.Queries.GetMyTickets;
using Whyland.Domain.Model.Catalog.Course.Identifiers;
using Whyland.Domain.Model.Commerce.Invoice.Identifiers;
using Whyland.Domain.Model.Identity.User.Identifiers;
using Whyland.Domain.Model.Identity.UserProfile.Enums;
using Whyland.Domain.Model.Support.Ticket.Enums;
using Whyland.Domain.Model.Support.Ticket.Identifiers;
using Whyland.Domain.Model.Support.TicketDepartment.Identifiers;
using Whyland.Domain.Model.Support.TicketTopic.Identifiers;
using Whyland.Shared.Dtos.Identity.Profile;
using Whyland.Shared.Dtos.Support;
using Whyland.Shared.Errors;
using Whyland.Shared.Filters;
using Whyland.Web.Common.Formatting;
using Whyland.Web.ViewModels;

namespace Whyland.Web.Controllers;

/// <summary>The signed-in account's own pages, rendered from the public profile template: the dashboard, the edit form, the purchases, the wishlist, the payment history and the invoices.</summary>
/// <param name="dispatcher">Sends the profile commands and queries to the application layer.</param>
/// <param name="currentUser">Supplies the signed-in user id for every action.</param>
[Authorize]
public sealed class ProfileController(IDispatcher dispatcher, ICurrentUserService currentUser) : Controller
{
    #region Reads

    /// <summary>Renders the dashboard: identity, contact data and the membership date.</summary>
    /// <param name="ct">A token to cancel the request.</param>
    /// <returns>The rendered view.</returns>
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var account = await ReadAccountAsync(ct);
        if (account is null)
            return SignInAgain();

        return View(new ProfileDashboardViewModel { Account = account });
    }

    /// <summary>Renders the edit form filled with the stored values.</summary>
    /// <param name="ct">A token to cancel the request.</param>
    /// <returns>The rendered view.</returns>
    [HttpGet]
    public async Task<IActionResult> Edit(CancellationToken ct)
    {
        var account = await ReadAccountAsync(ct);
        if (account is null)
            return SignInAgain();

        return View(ToEditViewModel(account));
    }

    /// <summary>Renders one page of the purchased courses with their learning progress.</summary>
    /// <param name="page">The page to show; out-of-range numbers are settled by the query.</param>
    /// <param name="ct">A token to cancel the request.</param>
    /// <returns>The rendered view.</returns>
    [HttpGet]
    public async Task<IActionResult> Courses(int page = 1, CancellationToken ct = default)
    {
        var account = await ReadAccountAsync(ct);
        if (account is null)
            return SignInAgain();

        var result = await dispatcher.Send(new GetProfileCoursesQuery(UserIdOf(account), page), ct);

        return View(new ProfileCoursesViewModel
        {
            Account = account,
            Courses = result.IsSuccess
                ? result.Data
                : new PagedResult<ProfileCourseItemDto>([], 1, ProfileListPaging.PageSize, 0),
        });
    }

    /// <summary>Renders one page of the wishlist.</summary>
    /// <param name="page">The page to show; out-of-range numbers are settled by the query.</param>
    /// <param name="ct">A token to cancel the request.</param>
    /// <returns>The rendered view.</returns>
    [HttpGet]
    public async Task<IActionResult> Favorites(int page = 1, CancellationToken ct = default)
    {
        var account = await ReadAccountAsync(ct);
        if (account is null)
            return SignInAgain();

        var result = await dispatcher.Send(new GetProfileFavoritesQuery(UserIdOf(account), page), ct);

        return View(new ProfileFavoritesViewModel
        {
            Account = account,
            Favorites = result.IsSuccess
                ? result.Data
                : new PagedResult<ProfileFavoriteItemDto>([], 1, ProfileListPaging.PageSize, 0),
        });
    }

    /// <summary>Renders the payment history of every order the account placed.</summary>
    /// <param name="ct">A token to cancel the request.</param>
    /// <returns>The rendered view.</returns>
    [HttpGet]
    public async Task<IActionResult> Payments(CancellationToken ct)
    {
        var account = await ReadAccountAsync(ct);
        if (account is null)
            return SignInAgain();

        var result = await dispatcher.Send(new GetProfilePaymentsQuery(UserIdOf(account)), ct);

        return View(new ProfilePaymentsViewModel
        {
            Account = account,
            Payments = result.IsSuccess ? result.Data : [],
        });
    }

    /// <summary>Renders the invoices issued for the account.</summary>
    /// <param name="ct">A token to cancel the request.</param>
    /// <returns>The rendered view.</returns>
    [HttpGet]
    public async Task<IActionResult> Invoices(CancellationToken ct)
    {
        var account = await ReadAccountAsync(ct);
        if (account is null)
            return SignInAgain();

        var result = await dispatcher.Send(new GetProfileInvoicesQuery(UserIdOf(account)), ct);

        return View(new ProfileInvoicesViewModel
        {
            Account = account,
            Invoices = result.IsSuccess ? result.Data : [],
        });
    }

    /// <summary>Renders one invoice with its lines. The account id is part of the query, so an invoice that belongs to somebody else reads nothing and is answered with a 404 like a non-existent one.</summary>
    /// <param name="id">The invoice identifier from the route.</param>
    /// <param name="ct">A token to cancel the request.</param>
    /// <returns>The rendered view.</returns>
    [HttpGet]
    public async Task<IActionResult> Invoice(Guid id, CancellationToken ct)
    {
        var account = await ReadAccountAsync(ct);
        if (account is null)
            return SignInAgain();

        var result = await dispatcher.Send(
            new GetProfileInvoiceQuery(UserIdOf(account), InvoiceId.From(id)), ct);

        if (result.IsFailure)
            return NotFound();

        return View(new ProfileInvoiceViewModel
        {
            Account = account,
            Invoice = result.Data!,
        });
    }

    /// <summary>Downloads one invoice as a PDF rendered from its stored snapshot. Like the page, the account id is part of the query, so somebody else's invoice answers 404.</summary>
    /// <param name="id">The invoice identifier from the route.</param>
    /// <param name="ct">A token to cancel the request.</param>
    /// <returns>The file response.</returns>
    [HttpGet]
    public async Task<IActionResult> InvoicePdf(Guid id, CancellationToken ct)
    {
        var account = await ReadAccountAsync(ct);
        if (account is null)
            return SignInAgain();

        var result = await dispatcher.Send(
            new GetInvoicePdfQuery(UserIdOf(account), InvoiceId.From(id)), ct);

        if (result.IsFailure || result.Data is null)
            return NotFound();

        return File(result.Data.Content, "application/pdf", result.Data.FileName);
    }

    /// <summary>Renders the customer's support tickets list with optional status filtering.</summary>
    /// <param name="status">Optional lifecycle status filter.</param>
    /// <param name="page">1-based page number.</param>
    /// <param name="ct">A token to cancel the request.</param>
    /// <returns>The rendered view.</returns>
    [HttpGet("profile/tickets")]
    public async Task<IActionResult> Tickets(TicketStatus? status = null, int page = 1, CancellationToken ct = default)
    {
        var account = await ReadAccountAsync(ct);
        if (account is null)
            return SignInAgain();

        var uid = UserIdOf(account);
        var listResult = await dispatcher.Send(new GetProfileTicketsQuery(uid, status, page, 10), ct);
        var answeredResult = await dispatcher.Send(new GetProfileTicketsQuery(uid, TicketStatus.Answered, 1, 1), ct);

        return View(new ProfileTicketsViewModel
        {
            Account = account,
            SelectedStatus = status,
            Tickets = listResult.IsSuccess
                ? listResult.Data!
                : new PagedResult<ProfileTicketListItemDto>([], 1, 10, 0),
            AnsweredCount = answeredResult.IsSuccess ? (int)answeredResult.Data!.TotalCount : 0,
        });
    }

    /// <summary>Renders the «ثبت تیکت جدید» form with dynamic departments and topics.</summary>
    /// <param name="ct">A token to cancel the request.</param>
    /// <returns>The rendered view.</returns>
    [HttpGet("profile/tickets/new")]
    public async Task<IActionResult> NewTicket(CancellationToken ct)
    {
        var account = await ReadAccountAsync(ct);
        if (account is null)
            return SignInAgain();

        var optionsResult = await dispatcher.Send(new GetSupportDepartmentOptionsQuery(), ct);

        return View(new ProfileNewTicketViewModel
        {
            Account = account,
            Departments = optionsResult.IsSuccess ? optionsResult.Data! : [],
        });
    }

    /// <summary>Renders one support ticket conversation thread owned by the signed-in customer.</summary>
    /// <param name="id">Ticket GUID from the route.</param>
    /// <param name="ct">A token to cancel the request.</param>
    /// <returns>The rendered view, or 404 when not found or owned by another user.</returns>
    [HttpGet("profile/tickets/{id:guid}")]
    public async Task<IActionResult> TicketDetails(Guid id, CancellationToken ct)
    {
        var account = await ReadAccountAsync(ct);
        if (account is null)
            return SignInAgain();

        var result = await dispatcher.Send(
            new GetProfileTicketDetailsQuery(UserIdOf(account), TicketId.From(id)),
            ct);

        if (result.IsFailure || result.Data is null)
            return NotFound();

        return View(new ProfileTicketDetailsViewModel
        {
            Account = account,
            Ticket = result.Data,
        });
    }

    #endregion

    #region Mutations

    /// <summary>Stores the editable details: name and e-mail on the account, birth date and gender on the profile row, and an optional new avatar.</summary>
    /// <param name="model">The submitted form.</param>
    /// <param name="ct">A token to cancel the request.</param>
    /// <returns>The JSON envelope the edit form acts on.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ProfileEditFormModel model, CancellationToken ct)
    {
        var userId = currentUser.UserId;
        if (userId is null)
            return SignInAgain();

        var account = await ReadAccountAsync(ct);
        if (account is null)
            return SignInAgain();

        if (!DisplayFormat.TryParseJalali(model.BirthDate, out var birthDate))
            return EditWithError("تاریخ تولد معتبر نیست.", model, account);

        Stream? uploadStream = null;

        try
        {
            ProfileAvatarUpload? avatar = null;

            // The file is named "Avatar" in the form; the template's input id is only for the preview.
            if (model.Avatar is { Length: > 0 } file)
            {
                uploadStream = file.OpenReadStream();
                avatar = new ProfileAvatarUpload(
                    uploadStream,
                    file.FileName,
                    file.ContentType,
                    file.Length);
            }

            var result = await dispatcher.Send(
                new UpdateProfileCommand(
                    userId.Value,
                    model.FirstName,
                    model.LastName,
                    model.Email,
                    birthDate,
                    model.Gender,
                    avatar,
                    model.RemoveAvatar),
                ct);

            if (result.IsFailure)
                return EditWithError(result.Error.Description, model, account);
        }
        finally
        {
            if (uploadStream is not null)
                await uploadStream.DisposeAsync();
        }

        TempData["ProfileMessage"] = "اطلاعات حساب شما ذخیره شد.";
        return RedirectToAction(nameof(Index), controllerName:"Profile");
    }

    /// <summary>Removes one course from the wishlist and returns to the same page.</summary>
    /// <param name="courseId">The course the remove button belonged to.</param>
    /// <param name="ct">A token to cancel the request.</param>
    /// <returns>A redirect to the follow-up action.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveFavorite(long courseId, CancellationToken ct)
    {
        var userId = currentUser.UserId;
        if (userId is null)
            return SignInAgain();

        var result = await dispatcher.Send(
            new RemoveFavoriteCommand(userId.Value, CourseId.From(courseId)), ct);

        if (result.IsFailure)
            TempData["ProfileError"] = result.Error.Description;
        else
            TempData["ProfileMessage"] = "دوره از علاقه‌مندی‌ها حذف شد.";

        // Back to the first page: the removed row may have been the only one on the page that was
        // showing, and a page that no longer exists would be an empty wishlist.
        return RedirectToAction(nameof(Favorites));
    }

    /// <summary>Submits a new customer support ticket with optional file attachments.</summary>
    /// <param name="model">Submitted ticket form.</param>
    /// <param name="ct">A token to cancel the request.</param>
    /// <returns>Redirect to the newly created ticket thread, or redisplay with validation errors.</returns>
    [HttpPost("profile/tickets/new")]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting(RateLimitingExtensions.TicketCreatePolicy)]
    public async Task<IActionResult> NewTicket(CreateTicketFormModel model, CancellationToken ct)
    {
        var account = await ReadAccountAsync(ct);
        if (account is null)
            return SignInAgain();

        var streams = new List<Stream>();
        try
        {
            var uploads = new List<TicketAttachmentUpload>();
            if (model.Attachments is { Count: > 0 })
            {
                foreach (var file in model.Attachments.Where(f => f.Length > 0))
                {
                    var stream = file.OpenReadStream();
                    streams.Add(stream);
                    uploads.Add(new TicketAttachmentUpload(stream, file.FileName, file.ContentType, file.Length));
                }
            }

            var result = await dispatcher.Send(
                new CreateTicketCommand(
                    UserIdOf(account),
                    TicketDepartmentId.From(model.DepartmentId),
                    TicketTopicId.From(model.TopicId),
                    model.Subject,
                    model.Body,
                    uploads),
                ct);

            if (result.IsFailure)
            {
                var optionsResult = await dispatcher.Send(new GetSupportDepartmentOptionsQuery(), ct);
                ViewData["Error"] = ExtractErrorMessage(result.Error);
                return View(new ProfileNewTicketViewModel
                {
                    Account = account,
                    Departments = optionsResult.IsSuccess ? optionsResult.Data! : [],
                    Form = model,
                });
            }

            TempData["ProfileMessage"] = "تیکت شما با موفقیت ثبت شد.";
            return RedirectToAction(nameof(TicketDetails), new { id = result.Data.Value });
        }
        finally
        {
            foreach (var s in streams)
                await s.DisposeAsync();
        }
    }

    /// <summary>Appends a customer reply (and reopens within the 7-day window) on an existing ticket.</summary>
    /// <param name="id">Ticket GUID from the route.</param>
    /// <param name="body">Required reply plain text.</param>
    /// <param name="attachments">Optional file attachments.</param>
    /// <param name="ct">A token to cancel the request.</param>
    /// <returns>JSON payload for AJAX thread updates, or redirect fallback.</returns>
    [HttpPost("profile/tickets/{id:guid}/reply")]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting(RateLimitingExtensions.TicketReplyPolicy)]
    public async Task<IActionResult> ReplyTicket(
        Guid id,
        [FromForm] string body,
        [FromForm] List<IFormFile>? attachments,
        CancellationToken ct)
    {
        var isAjax = string.Equals(Request.Headers.XRequestedWith, "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);
        var account = await ReadAccountAsync(ct);
        if (account is null)
            return isAjax ? Unauthorized(new { isSuccess = false, message = "لطفاً مجدداً وارد حساب کاربری شوید." }) : SignInAgain();

        var fullName = $"{account.FirstName} {account.LastName}".Trim();
        var streams = new List<Stream>();

        try
        {
            var uploads = new List<TicketAttachmentUpload>();
            if (attachments is { Count: > 0 })
            {
                foreach (var file in attachments.Where(f => f.Length > 0))
                {
                    var stream = file.OpenReadStream();
                    streams.Add(stream);
                    uploads.Add(new TicketAttachmentUpload(stream, file.FileName, file.ContentType, file.Length));
                }
            }

            var result = await dispatcher.Send(
                new AddCustomerTicketReplyCommand(
                    UserIdOf(account),
                    fullName,
                    TicketId.From(id),
                    body,
                    uploads),
                ct);

            if (result.IsFailure)
            {
                var errMsg = ExtractErrorMessage(result.Error);
                if (isAjax)
                    return BadRequest(new { isSuccess = false, message = errMsg });

                TempData["ProfileError"] = errMsg;
                return RedirectToAction(nameof(TicketDetails), new { id });
            }

            if (isAjax)
            {
                return Json(new
                {
                    isSuccess = true,
                    data = result.Data,
                    createdAtJalali = SupportDateText.JalaliDateTime(result.Data!.CreatedAt),
                });
            }

            TempData["ProfileMessage"] = "پاسخ شما ثبت شد.";
            return RedirectToAction(nameof(TicketDetails), new { id });
        }
        finally
        {
            foreach (var s in streams)
                await s.DisposeAsync();
        }
    }

    /// <summary>Closes a ticket owned by the signed-in customer.</summary>
    /// <param name="id">Ticket GUID from the route.</param>
    /// <param name="ct">A token to cancel the request.</param>
    /// <returns>Redirect back to the ticket thread.</returns>
    [HttpPost("profile/tickets/{id:guid}/close")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CloseTicket(Guid id, CancellationToken ct)
    {
        var userId = currentUser.UserId;
        if (userId is null)
            return SignInAgain();

        var result = await dispatcher.Send(new CloseCustomerTicketCommand(userId.Value, TicketId.From(id)), ct);
        if (result.IsFailure)
            TempData["ProfileError"] = ExtractErrorMessage(result.Error);
        else
            TempData["ProfileMessage"] = "تیکت شما بسته شد.";

        return RedirectToAction(nameof(TicketDetails), new { id });
    }

    #endregion

    /// <summary>Reads the account behind the cookie. A null answer means the session is no longer usable — missing id or an account that is gone — and every action sends the visitor to the sign-in page.</summary>
    /// <param name="ct">A token to cancel the read.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    private async Task<ProfileAccountDto?> ReadAccountAsync(CancellationToken ct)
    {
        var userId = currentUser.UserId;
        if (userId is null)
            return null;

        var result = await dispatcher.Send(new GetProfileAccountQuery(userId.Value), ct);
        return result.IsSuccess ? result.Data : null;
    }

    /// <summary>The account id of a row that was just read, for the queries that need one.</summary>
    /// <param name="account">The account row.</param>
    /// <returns>The account id of the row.</returns>
    private static UserId UserIdOf(ProfileAccountDto account) => UserId.From(account.Id);

    /// <summary>Builds the edit form from a stored account.</summary>
    /// <param name="account">The account row.</param>
    /// <returns>The edit form built from the account.</returns>
    private static ProfileEditViewModel ToEditViewModel(ProfileAccountDto account) => new()
    {
        Account = account,
        Form = new ProfileEditFormModel
        {
            FirstName = account.FirstName,
            LastName = account.LastName,
            Email = account.Email,
            BirthDate = DisplayFormat.JalaliInput(account.BirthDate),
            Gender = (Gender?)account.Gender,
        },
    };

    /// <summary>Redisplays the edit form with an error toast and the submitted values, so a rejected field is not silently reset to what the database holds.</summary>
    /// <param name="message">The error to show.</param>
    /// <param name="model">The submitted form.</param>
    /// <param name="account">The account row the sidebar renders.</param>
    /// <returns>The rendered view.</returns>
    private IActionResult EditWithError(string? message, ProfileEditFormModel model, ProfileAccountDto account)
    {
        ViewData["Error"] = message;

        // The picker field is a text box, so the submitted text is what has to come back. The file is
        // not kept: a second attempt has to choose it again, like every other upload form.
        return View("Edit", new ProfileEditViewModel
        {
            Account = account,
            Form = model,
        });
    }

    /// <summary>Sends a request without a usable session back to the sign-in page.</summary>
    /// <returns>A redirect to the sign-in page.</returns>
    private IActionResult SignInAgain() =>
        RedirectToAction(nameof(AccountController.Login), "Account");

    private static string ExtractErrorMessage(Error error)
    {
        if (error.Arguments?.TryGetValue("Errors", out var nested) == true
            && nested is IEnumerable<Error> errors)
        {
            return string.Join(' ', errors.Select(x => x.Description));
        }

        return error.Description ?? "خطایی در انجام عملیات رخ داد.";
    }
}
