namespace Whyland.Application.Features.Profile;

/// <summary>
/// The page size of the account's own lists and the rule that turns a page number the browser sent
/// into one that can be read. The lists are read on the server, so a page that does not exist is
/// answered with the last real page instead of an empty screen.
/// </summary>
public static class ProfileListPaging
{
    /// <summary>How many rows one page of the profile lists holds.</summary>
    public const int PageSize = 6;

    /// <summary>Clamps a page number to the first page or above.</summary>
    /// <param name="page">The page the browser asked for.</param>
    public static int NormalizePage(int page) => page < 1 ? 1 : page;
}
