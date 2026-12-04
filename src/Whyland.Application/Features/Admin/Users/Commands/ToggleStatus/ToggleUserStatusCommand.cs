namespace Whyland.Application.Features.Admin.Users.Commands.ToggleStatus;

/// <summary>Flips an account between active and inactive; an inactive account cannot sign in.</summary>
/// <param name="Id">The account to change.</param>
public sealed record ToggleUserStatusCommand(UserId Id) : ICommand<bool>;
