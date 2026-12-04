namespace Whyland.Application.Features.Profile.Commands.AddFavorite;

/// <summary>Command that puts one published course on the signed-in account's wishlist, as the heart button on the course page asks.</summary>
/// <param name="UserId">The account that owns the link; taken from the cookie, never from the form.</param>
/// <param name="CourseId">The course to save.</param>
public sealed record AddFavoriteCommand(UserId UserId, CourseId CourseId) : ICommand;
