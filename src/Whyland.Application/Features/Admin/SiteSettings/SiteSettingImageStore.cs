using Whyland.Application.Common.Abstractions.Storage;

namespace Whyland.Application.Features.Admin.SiteSettings;

/// <summary>
/// Manages uploaded branding and SEO images (<c>logo_dark</c>, <c>logo_light</c>, <c>favicon</c>,
/// <c>og_image</c>) for <c>SiteSetting</c> entries.
/// </summary>
/// <remarks>
/// Setting rows persist complete web URLs rather than storage-relative paths so seeded static theme
/// assets (under <c>/public/...</c> or <c>/admin/...</c>) and uploaded admin media (under
/// <c>/uploads/images/settings/originals/...</c>) resolve uniformly across views and meta tags, while
/// cleanup only ever deletes files under our owned managed prefix.
/// </remarks>
public static class SiteSettingImageStore
{
    #region Constants

    /// <summary>Logical storage area key configured under <c>FileStorage:Areas</c> for site settings media.</summary>
    public const string AreaKey = "Settings";

    /// <summary>Public HTTP path prefix under which stored image areas are served.</summary>
    public const string PublicRoot = "/uploads/images/";

    /// <summary>Owned directory prefix identifying files uploaded through this image store.</summary>
    private const string ManagedUrlPrefix = "/uploads/images/settings/originals/";

    #endregion

    #region Operations

    /// <summary>
    /// Stores an uploaded site-setting image using the shared storage service while preserving its format.
    /// </summary>
    /// <remarks>
    /// WebP conversion and thumbnails are intentionally disabled so favicons and transparent PNG logos retain
    /// their exact format without generating unused thumbnail files.
    /// </remarks>
    /// <param name="storage">The image storage abstraction validating and persisting the file.</param>
    /// <param name="upload">The buffered image stream, file name and content metadata from the admin form.</param>
    /// <param name="ct">A token to cancel the asynchronous write operation.</param>
    /// <returns>The persisted <see cref="StoredImage"/> metadata, or a validation/storage error.</returns>
    public static Task<Result<StoredImage>> SaveAsync(
        IImageStorageService storage,
        SiteSettingImageUpload upload,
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
                ConvertToWebP = false,
            },
            ct);

    /// <summary>
    /// Deletes a previously uploaded settings image when replaced or cleared.
    /// </summary>
    /// <remarks>
    /// Seeded static theme assets (e.g. <c>/public/assets/images/logo.png</c>) do not start with
    /// <see cref="ManagedUrlPrefix"/> and are safely ignored so static assets are never deleted.
    /// </remarks>
    /// <param name="storage">The image storage abstraction performing deletion inside the <c>Settings</c> area.</param>
    /// <param name="url">The stored public URL currently persisted on the setting row, or <c>null</c>.</param>
    /// <param name="ct">A token to cancel the asynchronous delete operation.</param>
    /// <returns><see cref="Result.Success"/> when deleted or skipped; otherwise the storage failure.</returns>
    public static Task<Result> DeleteByUrlAsync(
        IImageStorageService storage,
        string? url,
        CancellationToken ct = default)
    {
        var fileName = FileNameOf(url);
        if (fileName is null)
            return Task.FromResult(Result.Success());

        return storage.DeleteAsync(AreaKey, fileName, ct);
    }

    /// <summary>
    /// Converts a storage-relative path returned by <see cref="IImageStorageService"/> into a public web URL.
    /// </summary>
    /// <param name="storedRelativePath">Relative path returned in <see cref="StoredImage.RelativePath"/>.</param>
    /// <returns>Root-relative public URL starting with <see cref="PublicRoot"/>.</returns>
    public static string ToPublicUrl(string storedRelativePath)
        => PublicRoot + storedRelativePath.Trim().TrimStart('/');

    /// <summary>
    /// Extracts the managed file name from a setting URL when it belongs to this store's upload directory.
    /// </summary>
    /// <param name="value">Stored URL value to inspect.</param>
    /// <returns>The bare file name if managed by this store; otherwise <c>null</c>.</returns>
    public static string? FileNameOf(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var normalized = value.Trim().Replace('\\', '/');
        if (!normalized.StartsWith(ManagedUrlPrefix, StringComparison.OrdinalIgnoreCase))
            return null;

        var fileName = Path.GetFileName(normalized);
        return string.IsNullOrWhiteSpace(fileName) ? null : fileName;
    }

    #endregion
}

/// <summary>
/// Stream upload wrapper carrying an uploaded logo, favicon, or Open Graph image from the admin panel.
/// </summary>
/// <remarks>
/// Wraps framework-neutral stream metadata so the Application layer stays decoupled from <c>IFormFile</c>.
/// </remarks>
/// <param name="Content">Readable stream of the uploaded image payload.</param>
/// <param name="FileName">Original client file name used for extension checks.</param>
/// <param name="ContentType">Reported MIME type of the uploaded file.</param>
/// <param name="Length">Declared payload size in bytes.</param>
public sealed record SiteSettingImageUpload(
    Stream Content,
    string FileName,
    string? ContentType,
    long Length);
