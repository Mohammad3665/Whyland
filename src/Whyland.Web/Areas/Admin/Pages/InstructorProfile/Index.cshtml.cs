using Whyland.Application.Features.Admin.InstructorProfiles;
using Whyland.Application.Features.Admin.InstructorProfiles.Commands.Create;
using Whyland.Application.Features.Admin.InstructorProfiles.Commands.Update;
using Whyland.Application.Features.Admin.InstructorProfiles.Queries.GetById;
using Whyland.Application.Features.Admin.InstructorProfiles.Queries.GetFilterFields;
using Whyland.Application.Features.Admin.InstructorProfiles.Queries.GetForDataTable;
using Whyland.Application.Features.Admin.InstructorProfiles.Queries.GetFormOptions;
using Whyland.Domain.Model.Identity.InstructorProfile.Identifiers;
using Whyland.Domain.Model.Identity.User.Identifiers;
using Whyland.Shared.Filters;

namespace Whyland.Web.Areas.Admin.Pages.InstructorProfile;

/// <summary>«مدرسین» admin page.</summary>
[HasPermission(Permissions.Users.View)]
public class IndexModel(
    IDispatcher dispatcher,
    IAuthorizationService authorizationService) : AdminPageModel(authorizationService)
{
    /// <summary>Renders the page; the table is filled by <see cref="OnGetRowsAsync"/>.</summary>
    public void OnGet()
    {
    }

    /// <summary>Returns one page of instructor profiles for the server-side table.</summary>
    /// <param name="filter">Paging, sorting and search parameters.</param>
    /// <param name="filters">Conditions built by the filter picker.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The JSON payload, or a failure status.</returns>
    public async Task<IActionResult> OnGetRowsAsync(
        DataTableFilter filter,
        List<FilterCondition>? filters,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(filter.SortColumn))
        {
            filter.SortColumn = "createdAt";
            filter.SortColumnDirection = "desc";
        }

        var result = await dispatcher.Send(
            new GetInstructorProfilesForDataTableQuery(filter, filters), ct);

        return result.IsSuccess
            ? new JsonResult(result.Data)
            : StatusCode(
                StatusCodes.Status500InternalServerError,
                new { isSuccess = false, message = MainMessage(result.Error) });
    }

    /// <summary>Returns the fields the generic filter picker can build conditions for.</summary>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The JSON payload, or a failure status.</returns>
    public async Task<IActionResult> OnGetFieldsAsync(CancellationToken ct)
    {
        var result = await dispatcher.Send(new GetInstructorProfileFilterFieldsQuery(), ct);

        return result.IsSuccess
            ? new JsonResult(new { isSuccess = true, data = result.Data })
            : StatusCode(
                StatusCodes.Status500InternalServerError,
                new { isSuccess = false, message = MainMessage(result.Error) });
    }

    /// <summary>Returns active accounts that do not have an instructor profile yet.</summary>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The JSON payload, or a failure status.</returns>
    public async Task<IActionResult> OnGetFormOptionsAsync(CancellationToken ct)
    {
        var result = await dispatcher.Send(new GetInstructorProfileFormOptionsQuery(), ct);

        return result.IsSuccess
            ? new JsonResult(new { isSuccess = true, data = result.Data })
            : StatusCode(
                StatusCodes.Status500InternalServerError,
                new { isSuccess = false, message = MainMessage(result.Error) });
    }

    /// <summary>Returns one instructor profile for the edit form.</summary>
    /// <param name="id">The identifier of the record.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The JSON payload, or a failure status.</returns>
    public async Task<IActionResult> OnGetDetailsAsync(InstructorProfileId id, CancellationToken ct)
    {
        var result = await dispatcher.Send(new GetInstructorProfileByIdQuery(id), ct);

        return result.IsSuccess
            ? new JsonResult(new { isSuccess = true, data = result.Data })
            : new JsonResult(new { isSuccess = false, message = MainMessage(result.Error) })
            {
                StatusCode = StatusCodes.Status400BadRequest,
            };
    }

    #region Mutations

    /// <summary>Creates an instructor profile from the full-screen form.</summary>
    /// <param name="input">The submitted form values.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The JSON payload, or a failure status.</returns>
    public async Task<IActionResult> OnPostCreateAsync(
        [FromForm] InstructorProfileFormInput input,
        CancellationToken ct)
    {
        var denied = await DenyUnlessAsync(Permissions.Users.Create);
        if (denied is not null)
            return denied;

        Stream? uploadStream = null;

        try
        {
            var image = ReadImage(input.Image, out uploadStream);
            var command = new CreateInstructorProfileCommand(
                input.UserId,
                input.Bio,
                input.Biography,
                input.Specialization,
                input.Website,
                input.LinkedIn,
                input.Instagram,
                input.ShebaNumber,
                input.BankAccountNumber,
                image);

            return ToJson(await dispatcher.Send(command, ct));
        }
        finally
        {
            if (uploadStream is not null)
                await uploadStream.DisposeAsync();
        }
    }

    /// <summary>Updates an instructor profile from the full-screen form.</summary>
    /// <param name="input">The submitted form values.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The JSON payload, or a failure status.</returns>
    public async Task<IActionResult> OnPostUpdateAsync(
        [FromForm] InstructorProfileFormInput input,
        CancellationToken ct)
    {
        var denied = await DenyUnlessAsync(Permissions.Users.Edit);
        if (denied is not null)
            return denied;

        Stream? uploadStream = null;

        try
        {
            var image = ReadImage(input.Image, out uploadStream);
            var command = new UpdateInstructorProfileCommand(
                input.Id,
                input.Bio,
                input.Biography,
                input.Specialization,
                input.Website,
                input.LinkedIn,
                input.Instagram,
                input.ShebaNumber,
                input.BankAccountNumber,
                input.RemoveImage,
                image);

            return ToJson(await dispatcher.Send(command, ct));
        }
        finally
        {
            if (uploadStream is not null)
                await uploadStream.DisposeAsync();
        }
    }

    #endregion

    /// <summary>Adapts an upload to the application contract and returns the stream to dispose.</summary>
    /// <param name="file">The file.</param>
    /// <param name="uploadStream">The upload stream.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    private static InstructorProfileImageUpload? ReadImage(
        IFormFile? file,
        out Stream? uploadStream)
    {
        uploadStream = null;

        if (file is not { Length: > 0 })
            return null;

        uploadStream = file.OpenReadStream();
        return new InstructorProfileImageUpload(
            uploadStream,
            file.FileName,
            file.ContentType,
            file.Length);
    }

    /// <summary>The multipart form shape the full-screen instructor form posts.</summary>
    public sealed class InstructorProfileFormInput
    {
        /// <summary>The profile identifier, bound from the form.</summary>
        public InstructorProfileId Id { get; set; }
        /// <summary>The account the profile belongs to.</summary>
        public UserId UserId { get; set; }
        /// <summary>A short introduction shown above the biography.</summary>
        public string? Bio { get; set; }
        /// <summary>The full biography.</summary>
        public string? Biography { get; set; }
        /// <summary>The instructor's field of expertise.</summary>
        public string? Specialization { get; set; }
        /// <summary>The personal website address.</summary>
        public string? Website { get; set; }
        /// <summary>The LinkedIn profile address.</summary>
        public string? LinkedIn { get; set; }
        /// <summary>The Instagram profile address.</summary>
        public string? Instagram { get; set; }
        /// <summary>The IBAN the instructor is paid into.</summary>
        public string? ShebaNumber { get; set; }
        /// <summary>The bank account number.</summary>
        public string? BankAccountNumber { get; set; }
        /// <summary>Whether the current image is removed.</summary>
        public bool RemoveImage { get; set; }
        /// <summary>The uploaded image, when one was chosen.</summary>
        public IFormFile? Image { get; set; }
    }
}
