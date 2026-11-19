namespace Whyland.Application.Features.Profile.Commands.RemoveFavorite;

/// <summary>
/// Command that removes one course from the signed-in account's wishlist, as the remove button on the
/// «دوره‌های مورد علاقه» page asks.
/// </summary>
/// <param name="UserId">The account that owns the link; taken from the cookie, never from the form.</param>
/// <param name="CourseId">The course to remove.</param>
public sealed record RemoveFavoriteCommand(UserId UserId, CourseId CourseId) : ICommand;
