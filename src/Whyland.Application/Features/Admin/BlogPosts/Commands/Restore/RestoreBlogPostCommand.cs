namespace Whyland.Application.Features.Admin.BlogPosts.Commands.Restore;

/// <summary>
/// Command that brings a soft-deleted blog post back into the live listing.
/// </summary>
/// <param name="Id">The identifier of the post to restore.</param>
public sealed record RestoreBlogPostCommand(BlogPostId Id) : ICommand;
