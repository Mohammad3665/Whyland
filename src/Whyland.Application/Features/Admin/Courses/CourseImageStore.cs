using Whyland.Application.Common.Abstractions.Storage;

namespace Whyland.Application.Features.Admin.Courses;

/// <summary>The one place that knows where course images live and how a stored path becomes a public URL.</summary>
public static class CourseImageStore
{
    /// <summary>Logical area configured for course images under <c>FileStorage:Areas</c>.</summary>
    public const string AreaKey = "Course";

    /// <summary>Public prefix the storage root is served under.</summary>
    public const string PublicRoot = "/uploads/images/";

    /// <summary>Directory segment the full-size image is stored in.</summary>
    private const string OriginalSegment = "/originals/";

    /// <summary>Directory segment the thumbnail is stored in.</summary>
    private const string ThumbnailSegment = "/thumbnails/";

    /// <summary>Stores one uploaded cover image with a thumbnail. Validation, re-encoding and local failures belong to the storage service, so its error is returned unchanged.</summary>
    /// <param name="storage">The image storage the file is written through.</param>
    /// <param name="upload">The upload.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result holding the stored image, or the reason the operation failed.</returns>
    public static Task<Result<StoredImage>> SaveAsync(
        IImageStorageService storage,
        CourseImageUpload upload,
        CancellationToken ct = default)
        => storage.SaveAsync(
            upload.Content,
            upload.FileName,
            upload.ContentType,
            upload.Length,
            AreaKey,
            new ImageStorageSaveOptions
            {
                GenerateThumbnail = true,
                OptimizeImage = true,
                ConvertToWebP = true,
            },
            ct);

    /// <summary>Deletes the file behind a stored relative path. Only paths this store owns are touched; anything else (a row written before the store existed, a hand-edited value) is ignored.</summary>
    /// <param name="storage">The image storage the file is written through.</param>
    /// <param name="storedPath">The stored path.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result, or the reason the operation failed.</returns>
    public static Task<Result> DeleteAsync(
        IImageStorageService storage,
        string? storedPath,
        CancellationToken ct = default)
    {
        var fileName = FileNameOf(storedPath);
        if (fileName is null)
            return Task.FromResult(Result.Success());

        return storage.DeleteAsync(AreaKey, fileName, ct);
    }

    /// <summary>Builds the public URL of a stored relative path, or null when there is no image.</summary>
    /// <param name="storedPath">The relative storage path or rooted URL persisted in the database.</param>
    /// <returns>The resolved public image URL, or <c>null</c> when blank.</returns>
    public static string? ToPublicUrl(string? storedPath)
    {
        if (string.IsNullOrWhiteSpace(storedPath))
            return null;

        var value = storedPath.Trim();
        if (value.StartsWith('/') ||
            value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return value;
        }

        return PublicRoot + value.TrimStart('/');
    }

    /// <summary>Builds the public URL of the thumbnail next to a stored original. The storage service writes both under the same file name, so only the directory segment changes.</summary>
    /// <param name="storedPath">The relative storage path or rooted URL persisted in the database.</param>
    /// <returns>The thumbnail public URL, or the direct URL when not inside managed storage.</returns>
    public static string? ToThumbnailUrl(string? storedPath)
    {
        var url = ToPublicUrl(storedPath);
        return url is not null && url.Contains(OriginalSegment, StringComparison.Ordinal)
            ? url.Replace(OriginalSegment, ThumbnailSegment, StringComparison.Ordinal)
            : url;
    }

    /// <summary>Returns the stored file name when the path belongs to the course image area.</summary>
    /// <param name="storedPath">The stored path.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    public static string? FileNameOf(string? storedPath)
    {
        if (string.IsNullOrWhiteSpace(storedPath))
            return null;

        var normalized = storedPath.Trim().Replace('\\', '/').TrimStart('/');

        // The service names files with a GUID and one of its output extensions; requiring the
        // course directory keeps an arbitrary value in the column from reaching the disk.
        if (!normalized.StartsWith("courses/originals/", StringComparison.Ordinal))
            return null;

        var fileName = Path.GetFileName(normalized);
        return string.IsNullOrWhiteSpace(fileName) ? null : fileName;
    }
}
