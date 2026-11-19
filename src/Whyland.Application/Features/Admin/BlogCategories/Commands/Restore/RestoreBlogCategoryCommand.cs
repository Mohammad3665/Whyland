namespace Whyland.Application.Features.Admin.BlogCategories.Commands.Restore;

/// <summary>
/// Command that brings a soft-deleted blog category back into the live listing.
/// </summary>
/// <param name="Id">The identifier of the category to restore.</param>
public sealed record RestoreBlogCategoryCommand(BlogCategoryId Id) : ICommand;
