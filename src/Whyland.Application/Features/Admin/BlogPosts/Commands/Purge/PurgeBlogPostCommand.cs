namespace Whyland.Application.Features.Admin.BlogPosts.Commands.Purge;

/// <summary>
/// Command that permanently deletes a soft-deleted blog post and its stored cover image — the hard
/// delete behind the trash page.
/// </summary>
/// <param name="Id">The identifier of the post to delete for good.</param>
public sealed record PurgeBlogPostCommand(BlogPostId Id) : ICommand;
