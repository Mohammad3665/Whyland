namespace Whyland.Application.Features.Admin.BlogCategories.Commands.Purge;

/// <summary>
/// Command that permanently deletes a soft-deleted blog category — the hard delete behind the trash
/// page.
/// </summary>
/// <param name="Id">The identifier of the category to delete for good.</param>
public sealed record PurgeBlogCategoryCommand(BlogCategoryId Id) : ICommand;
