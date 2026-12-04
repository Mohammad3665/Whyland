using Whyland.Application.Common.Abstractions.Storage;
using Whyland.Application.Features.Admin.InstructorProfiles;

namespace Whyland.Application.Features.Profile;

/// <summary>The one place that knows where profile avatars live and how a stored path becomes a public URL.</summary>
public static class ProfileImageStore
{
    /// <summary>Logical area configured for avatars under <c>FileStorage:Areas</c>.</summary>
    public const string AreaKey = "Profile";

    /// <summary>Public prefix the storage root is served under.</summary>
    public const string PublicRoot = "/uploads/images/";

    /// <summary>Directory segment an avatar is stored in.</summary>
    private const string OriginalSegment = "/originals/";

    /// <summary>Stores one uploaded avatar. It is re-encoded like every other public image but gets no thumbnail: the profile renders it at its own size.</summary>
    /// <param name="storage">The image storage the file is written through.</param>
    /// <param name="upload">The upload.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result holding the stored image, or the reason the operation failed.</returns>
    public static Task<Result<StoredImage>> SaveAsync(
        IImageStorageService storage,
        ProfileAvatarUpload upload,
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

    /// <summary>Deletes the file behind a stored relative path. Only paths this store owns are touched; anything else is ignored.</summary>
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

    /// <summary>Deletes a stored picture whichever of the two avatar stores wrote it.</summary>
    /// <param name="storage">The image storage service.</param>
    /// <param name="storedPath">The relative path held by either column, when any.</param>
    /// <param name="ct">A token to cancel the removal.</param>
    /// <returns>A successful result, or the reason the operation failed.</returns>
    public static Task<Result> DeleteStoredAsync(
        IImageStorageService storage,
        string? storedPath,
        CancellationToken ct = default)
        => InstructorProfileImageStore.IsOwnedPath(storedPath)
            ? InstructorProfileImageStore.DeleteAsync(storage, storedPath, ct)
            : DeleteAsync(storage, storedPath, ct);

    /// <summary>Builds the public URL of a stored relative path, or null when there is no avatar.</summary>
    /// <param name="storedPath">The stored path.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    public static string? ToPublicUrl(string? storedPath)
    {
        if (string.IsNullOrWhiteSpace(storedPath))
            return null;

        var value = storedPath.Trim();

        if (value.StartsWith('/') ||
            value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            return value;

        return PublicRoot + value.TrimStart('/');
    }

    /// <summary>Returns the stored file name when the path belongs to the avatar area.</summary>
    /// <param name="storedPath">The stored path.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    public static string? FileNameOf(string? storedPath)
    {
        if (string.IsNullOrWhiteSpace(storedPath))
            return null;

        var normalized = storedPath.Trim().Replace('\\', '/').TrimStart('/');

        // The service names files with a GUID and one of its output extensions; requiring the avatar
        // directory keeps an arbitrary value in the column from reaching the disk.
        if (!normalized.StartsWith("profiles/originals/", StringComparison.Ordinal))
            return null;

        var fileName = Path.GetFileName(normalized);
        return string.IsNullOrWhiteSpace(fileName) ? null : fileName;
    }
}
