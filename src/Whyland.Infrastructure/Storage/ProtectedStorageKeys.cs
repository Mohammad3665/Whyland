using Microsoft.Extensions.Hosting;

using Whyland.Application.Common.Options;

namespace Whyland.Infrastructure.Storage;

/// <summary>Guards for the storage keys of the protected media root.</summary>
public static class ProtectedStorageKeys
{
    /// <summary>Whether <paramref name="relativePath"/> addresses a file directly inside <paramref name="directory"/>.</summary>
    /// <param name="relativePath">The stored key, e.g. <c>videos/0f8a….mp4</c>.</param>
    /// <param name="directory">The area directory the key must live in, e.g. <c>videos</c>.</param>
    /// <returns>True when the path addresses a file inside the directory.</returns>
    public static bool IsValid(string? relativePath, string directory)
    {
        if (string.IsNullOrWhiteSpace(relativePath) || string.IsNullOrWhiteSpace(directory))
            return false;

        var normalized = relativePath.Trim().Replace('\\', '/');

        if (!normalized.StartsWith(directory + '/', StringComparison.OrdinalIgnoreCase))
            return false;

        var fileName = normalized[(directory.Length + 1)..];

        if (fileName.Contains('/'))
            return false;

        var extension = Path.GetExtension(fileName);

        if (extension is not { Length: >= 2 and <= 6 })
            return false;
        if (extension[0] != '.' || !extension[1..].All(char.IsAsciiLetterOrDigit))
            return false;

        var name = Path.GetFileNameWithoutExtension(fileName);

        return name.Length == 32 && name.All(char.IsAsciiHexDigit);
    }

    /// <summary>Resolves the absolute directory a configured relative media root points at.</summary>
    /// <param name="rootPath">The configured root, either absolute or content-root relative.</param>
    /// <param name="environment">The host environment providing the content root.</param>
    /// <returns>The absolute directory the root points at.</returns>
    public static string ResolveRootPath(string rootPath, IHostEnvironment environment)
    {
        return Path.IsPathRooted(rootPath)
            ? Path.GetFullPath(rootPath)
            : Path.GetFullPath(Path.Combine(environment.ContentRootPath, rootPath));
    }
}
