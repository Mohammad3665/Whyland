using System.Text.Json.Serialization;

namespace Whyland.Shared.Enums;

/// <summary>
/// The per-user watch state of one episode as the public curriculum shows it (s7.7.4).
/// It mirrors the stored <c>EpisodeWatchStatus</c> without locking, which is derived from access
/// rather than stored, and without the audit fields of the progress row.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum EpisodeWatchState
{
    /// <summary>The account has not started this episode.</summary>
    NotWatched = 0,

    /// <summary>The account watched part of it and has not passed the completion threshold.</summary>
    InProgress = 1,

    /// <summary>The account passed the completion threshold (s7.7.4.1).</summary>
    Watched = 2
}
