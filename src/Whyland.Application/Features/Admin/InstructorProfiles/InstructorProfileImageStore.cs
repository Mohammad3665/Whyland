using Whyland.Application.Common.Abstractions.Storage;

namespace Whyland.Application.Features.Admin.InstructorProfiles;

/// <summary>The one place that knows where instructor images live and how a stored path becomes a URL.</summary>
public static class InstructorProfileImageStore
{
    /// <summary>Logical area configured for instructor images under <c>FileStorage:Areas</c>.</summary>
    public const string AreaKey = "Instructor";

    /// <summary>Public prefix the storage root is served under.</summary>
    public const string PublicRoot = "/uploads/images/";

    /// <summary>Directory segment the full-size image is stored in.</summary>
    private const string OriginalSegment = "/originals/";

    /// <summary>Stores one image, re-encoded and optimized by the storage service.</summary>
    /// <param name="storage">The image storage the file is written through.</param>
    /// <param name="upload">The upload.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result holding the stored image, or the reason the operation failed.</returns>
    public static Task<Result<StoredImage>> SaveAsync(
        IImageStorageService storage,
        InstructorProfileImageUpload upload,
        CancellationToken ct = default)
        => storage.SaveAsync(
            upload.Content,
            upload.FileName,
            upload.ContentType,
            upload.Length,
            AreaKey,
            new ImageStorageSaveOptions
            {
                GenerateThumbnail = false,
                OptimizeImage = true,
                ConvertToWebP = true,
            },
            ct);

    /// <summary>Deletes the file behind a stored path; foreign paths are ignored.</summary>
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
        return fileName is null
            ? Task.FromResult(Result.Success())
            : storage.DeleteAsync(AreaKey, fileName, ct);
    }

    /// <summary>Builds the public URL of a stored path, or null when there is no image.</summary>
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

    /// <summary>Returns the stored file name when the path belongs to the instructor image area.</summary>
    /// <param name="storedPath">The stored path.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    public static string? FileNameOf(string? storedPath)
    {
        if (string.IsNullOrWhiteSpace(storedPath))
            return null;

        var normalized = storedPath.Trim().Replace('\\', '/').TrimStart('/');
        if (!normalized.StartsWith("instructors/originals/", StringComparison.Ordinal))
            return null;

        var fileName = Path.GetFileName(normalized);
        return string.IsNullOrWhiteSpace(fileName) ? null : fileName;
    }

    /// <summary>Returns the stored original path, which is what the entity column keeps.</summary>
    /// <param name="storedPath">The stored path.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    public static string? RelativePathOf(string? storedPath)
        => string.IsNullOrWhiteSpace(storedPath)
            ? null
            : storedPath.Trim().TrimStart('/');

    /// <summary>Whether a stored path is under the instructor originals directory.</summary>
    /// <param name="storedPath">The stored path.</param>
    /// <returns>True when the path points into the instructor originals directory.</returns>
    public static bool IsOwnedPath(string? storedPath)
        => !string.IsNullOrWhiteSpace(storedPath) &&
           storedPath.Trim().Replace('\\', '/').TrimStart('/')
               .StartsWith("instructors/originals/", StringComparison.Ordinal);

    /// <summary>The directory segment used by the store; kept for callers that compare paths.</summary>
    public static string DirectorySegment => OriginalSegment.Trim('/');
}
