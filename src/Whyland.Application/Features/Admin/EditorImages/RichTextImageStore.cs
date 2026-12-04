using System.Text.RegularExpressions;

using Whyland.Application.Common.Abstractions.Storage;

namespace Whyland.Application.Features.Admin.EditorImages;

/// <summary>The one place that knows where images uploaded from the admin rich-text editor live and which stored files a piece of HTML still references.</summary>
public static class RichTextImageStore
{
    #region Fields
    /// <summary>Logical area configured for editor images under <c>FileStorage:Areas</c>.</summary>
    public const string AreaKey = "Content";

    /// <summary>Public prefix the storage root is served under.</summary>
    private const string PublicRoot = "/uploads/images/";

    /// <summary>Directory segment that separates editor images from the other storage areas.</summary>
    private const string AreaSegment = "content/originals/";
    #endregion

    #region Helpers
    /// <summary>Matches the <c>src</c> of every image tag, single- or double-quoted.</summary>
    private static readonly Regex ImageSourceRegex = new(
        "<img\\b[^>]*\\bsrc\\s*=\\s*(?:\"(?<src>[^\"]*)\"|'(?<src>[^']*)')",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>Stores one image inserted in the editor. The storage service owns validation, resizing and encoding, so its error is returned unchanged.</summary>
    /// <param name="storage">The image storage service.</param>
    /// <param name="content">The uploaded bytes.</param>
    /// <param name="fileName">Original file name, used to check the extension.</param>
    /// <param name="contentType">Declared content type, when the transport provides one.</param>
    /// <param name="length">Declared length, re-checked against the bytes actually read.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result holding the stored image, or the reason the operation failed.</returns>
    public static Task<Result<StoredImage>> SaveAsync(
        IImageStorageService storage,
        Stream content,
        string fileName,
        string? contentType,
        long length,
        CancellationToken ct = default)
        => storage.SaveAsync(
            content,
            fileName,
            contentType,
            length,
            AreaKey,
            new ImageStorageSaveOptions
            {
                GenerateThumbnail = false,
                OptimizeImage = true,
                ConvertToWebP = true,
            },
            ct);

    /// <summary>Builds the URL an editor image is inserted with.</summary>
    /// <param name="relativePath">The stored path returned by <see cref="SaveAsync"/>.</param>
    /// <returns>The public URL the editor inserts for the stored image.</returns>
    public static string ToPublicUrl(string relativePath)
        => PublicRoot + relativePath.Trim().TrimStart('/');

    /// <summary>Deletes the editor images the previous HTML referenced but the new HTML no longer does.</summary>
    /// <param name="storage">The image storage service.</param>
    /// <param name="previousHtml">The HTML the row held before the edit.</param>
    /// <param name="currentHtml">The HTML that was just stored.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The file names that could not be deleted; an empty list on full success.</returns>
    public static Task<IReadOnlyList<string>> DeleteUnusedAsync(
        IImageStorageService storage,
        string? previousHtml,
        string? currentHtml,
        CancellationToken ct = default)
    {
        var keep = ExtractFileNames(currentHtml).ToHashSet(StringComparer.OrdinalIgnoreCase);

        return DeleteFilesAsync(
            storage,
            ExtractFileNames(previousHtml).Where(fileName => !keep.Contains(fileName)),
            ct);
    }

    /// <summary>Deletes every editor image referenced by the HTML, e.g. when its row is purged.</summary>
    /// <param name="storage">The image storage service.</param>
    /// <param name="html">The HTML whose images should be removed.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The file names that could not be deleted; an empty list on full success.</returns>
    public static Task<IReadOnlyList<string>> DeleteAllAsync(
        IImageStorageService storage,
        string? html,
        CancellationToken ct = default)
        => DeleteFilesAsync(storage, ExtractFileNames(html), ct);

    /// <summary>Returns the stored file names of the editor images the HTML references.</summary>
    /// <param name="html">Rich HTML stored in a column or submitted by the editor.</param>
    /// <returns>The file names the HTML still references.</returns>
    public static IReadOnlyList<string> ExtractFileNames(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
            return [];

        var fileNames = new List<string>();

        foreach (Match match in ImageSourceRegex.Matches(html))
        {
            var fileName = FileNameOf(match.Groups["src"].Value);
            if (fileName is not null && !fileNames.Contains(fileName, StringComparer.OrdinalIgnoreCase))
                fileNames.Add(fileName);
        }

        return fileNames;
    }

    /// <summary>Deletes the given files one by one, collecting the failures instead of stopping.</summary>
    /// <param name="storage">The image storage the file is written through.</param>
    /// <param name="fileNames">The file names.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The files that were removed.</returns>
    private static async Task<IReadOnlyList<string>> DeleteFilesAsync(
        IImageStorageService storage,
        IEnumerable<string> fileNames,
        CancellationToken ct)
    {
        var failed = new List<string>();

        foreach (var fileName in fileNames)
        {
            var deleted = await storage.DeleteAsync(AreaKey, fileName, ct);
            if (deleted.IsFailure)
                failed.Add(fileName);
        }

        return failed;
    }

    /// <summary>Returns the generated file name when the URL belongs to the editor image area.</summary>
    /// <param name="source">The markup the file name is read from.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    private static string? FileNameOf(string? source)
    {
        if (string.IsNullOrWhiteSpace(source))
            return null;

        var index = source.IndexOf(PublicRoot, StringComparison.OrdinalIgnoreCase);
        if (index < 0)
            return null;

        var path = source[(index + PublicRoot.Length)..];

        // A cache-busting query or fragment is not part of the stored path.
        var queryStart = path.IndexOfAny(['?', '#']);
        if (queryStart >= 0)
            path = path[..queryStart];

        if (!path.StartsWith(AreaSegment, StringComparison.OrdinalIgnoreCase))
            return null;

        var fileName = Path.GetFileName(path);

        return Guid.TryParseExact(Path.GetFileNameWithoutExtension(fileName), "N", out _)
               && Path.GetExtension(fileName).ToLowerInvariant() is ".jpg" or ".png" or ".webp"
            ? fileName
            : null;
    }
    #endregion
}
