namespace Whyland.Shared.Dtos.Identity.User;

/// <summary>An account as a picker needs it: the identifier that is submitted and the full name that is displayed.</summary>
/// <param name="Id">The account identifier.</param>
/// <param name="Name">The display name, first and last name together.</param>
public sealed record UserOptionDto(Guid Id, string Name);
