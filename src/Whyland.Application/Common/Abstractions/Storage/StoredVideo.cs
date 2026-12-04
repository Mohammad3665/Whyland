namespace Whyland.Application.Common.Abstractions.Storage;

/// <summary>Metadata of a video file accepted by the storage service.</summary>
/// <param name="RelativePath">The storage key: the protected root's server-relative directory plus file.</param>
/// <param name="SizeBytes">Size of the stored file on disk.</param>
/// <param name="Duration">Duration read from the MP4 header; the persisted episode duration.</param>
public sealed record StoredVideo(
    string RelativePath,
    long SizeBytes,
    TimeSpan Duration);
