namespace Whyland.Application.Common.Options;

/// <summary>Configuration options for the support ticketing module: customer reopen window and protected ticket-attachment limits.</summary>
public sealed class SupportOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Support";

    /// <summary>Number of days after a ticket is closed during which a customer reply reopens it (default: 7 days).</summary>
    public int ReopenWindowDays { get; set; } = 7;

    /// <summary>Root directory of protected media storage, relative to the web content root.</summary>
    public string RootPath { get; set; } = "wwwroot/uploads/media";

    /// <summary>Sub-directory inside <see cref="RootPath"/> dedicated to support ticket attachments.</summary>
    public string AttachmentDirectory { get; set; } = "support";

    /// <summary>Maximum allowed size of a single ticket attachment in bytes (default: 5 MB).</summary>
    public long MaxAttachmentSizeBytes { get; set; } = 5L * 1024 * 1024;

    /// <summary>Maximum number of attachments allowed on a single ticket message.</summary>
    public int MaxAttachmentsPerMessage { get; set; } = 3;

    /// <summary>Allowed file extensions (lowercase with leading dot). Verified against binary signatures on upload.</summary>
    public IReadOnlyList<string> AllowedExtensions { get; set; } =
    [
        ".jpg",
        ".jpeg",
        ".png",
        ".webp",
        ".pdf",
    ];
}
