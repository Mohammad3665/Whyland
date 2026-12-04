using Whyland.Application.Common.Abstractions.Storage;

namespace Whyland.Application.Features.Admin.EditorImages;

/// <summary>Handles <see cref="UploadEditorImageCommand"/> by storing the image through the shared image storage and returning the public URL the editor inserts into its HTML.</summary>
/// <param name="imageStorageService">Validates, re-encodes and writes the uploaded image.</param>
public sealed class UploadEditorImageCommandHandler(IImageStorageService imageStorageService)
    : ICommandHandler<UploadEditorImageCommand, string>
{
    /// <summary>Stores the image, or returns the storage error (too large, invalid image, write failure).</summary>
    /// <param name="command">The command to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result holding the string, or the reason the operation failed.</returns>
    public async Task<Result<string>> Handle(UploadEditorImageCommand command, CancellationToken ct)
    {
        var saved = await RichTextImageStore.SaveAsync(
            imageStorageService,
            command.Content,
            command.FileName,
            command.ContentType,
            command.Length,
            ct);

        if (saved.IsFailure)
            return saved.Error;

        return RichTextImageStore.ToPublicUrl(saved.Data!.RelativePath);
    }
}
