using System.Text.RegularExpressions;

namespace Whyland.Shared.Video;

/// <summary>Parses public Aparat video URLs into canonical embed iframe URLs for the course player.</summary>
public static partial class AparatVideoUrl
{
    #region Patterns

    /// <summary>Matches watch links (`aparat.com/v/{hash}`) and embed links (`embed/videohash/{hash}`).</summary>
    [GeneratedRegex(
        @"^https?://(?:www\.)?aparat\.com/(?:v/|video/video/embed/videohash/)(?<hash>[A-Za-z0-9]+)(?:[/?#].*)?$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AparatPattern();

    #endregion

    #region Conversion

    /// <summary>Converts an external episode video link into an Aparat embed URL when the link targets Aparat.</summary>
    /// <param name="url">The raw external video URL persisted on the episode.</param>
    /// <param name="embedUrl">When successful, receives the HTTPS Aparat embed iframe URL.</param>
    /// <returns><c>true</c> if <paramref name="url"/> is a valid Aparat link; otherwise <c>false</c>.</returns>
    public static bool TryGetEmbedUrl(string? url, out string embedUrl)
    {
        embedUrl = string.Empty;

        if (string.IsNullOrWhiteSpace(url))
            return false;

        var match = AparatPattern().Match(url.Trim());
        if (!match.Success)
            return false;

        var hash = match.Groups["hash"].Value;
        if (string.IsNullOrWhiteSpace(hash))
            return false;

        embedUrl = $"https://www.aparat.com/video/video/embed/videohash/{hash}/vt/frame";
        return true;
    }

    #endregion
}
