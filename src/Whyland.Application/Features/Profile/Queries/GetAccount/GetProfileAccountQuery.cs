namespace Whyland.Application.Features.Profile.Queries.GetAccount;

/// <summary>
/// Query that returns the signed-in account behind the profile dashboard: identity, contact data,
/// avatar, the optional personal fields and the counts the page shows.
/// </summary>
/// <param name="UserId">The account the cookie belongs to; never one a browser chose.</param>
public sealed record GetProfileAccountQuery(UserId UserId) : IQuery<ProfileAccountDto>;
