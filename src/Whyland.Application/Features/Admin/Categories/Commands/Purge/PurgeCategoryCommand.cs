namespace Whyland.Application.Features.Admin.Categories.Commands.Purge;

/// <summary>
/// Command that permanently deletes a soft-deleted category — the hard delete behind the trash page.
/// </summary>
/// <param name="Id">The identifier of the category to delete for good.</param>
public sealed record PurgeCategoryCommand(CategoryId Id) : ICommand;
