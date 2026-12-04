namespace Whyland.Application.Features.Public.Blog;

/// <summary>Shared normalization rules for the public blog query parameters so the controller, query handler and query repository agree on supported sort keys.</summary>
public static class PublicBlogOptions
{
    private static readonly string[] Sorts = ["newest", "popular", "oldest"];

    /// <summary>Normalizes a requested sort token to a known value, defaulting to <c>newest</c>.</summary>
    /// <param name="sort">The sort parameter from the query string.</param>
    /// <returns>The sort token, defaulting to <c>newest</c> when unknown.</returns>
    public static string NormalizeSort(string? sort)
    {
        var normalized = (sort ?? string.Empty).Trim().ToLowerInvariant();
        return Sorts.Contains(normalized) ? normalized : "newest";
    }
}
