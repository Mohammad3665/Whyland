namespace Whyland.Application.Features.Admin.Categories.Commands.Restore;

/// <summary>
/// Command that brings a soft-deleted category back into the live listing by clearing its deletion
/// stamp.
/// </summary>
/// <param name="Id">The identifier of the category to restore.</param>
public sealed record RestoreCategoryCommand(CategoryId Id) : ICommand;
