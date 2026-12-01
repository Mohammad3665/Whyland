namespace Whyland.Application.Common.Options;

/// <summary>
/// Playback accounting of the learning area (s7.7.4.1).
/// Bound from the <c>Learning</c> configuration section; the completion threshold is configuration
/// driven, as the SRS requires, instead of being hard-coded in the progress handler.
/// </summary>
public sealed class LearningOptions
{
    /// <summary>Configuration section this class binds from.</summary>
    public const string SectionName = "Learning";

    /// <summary>
    /// The share of an episode's duration the viewer must pass before it counts as watched; 0.9 means
    /// ninety percent, the example the SRS gives. Values outside (0, 1] are treated as 0.9.
    /// </summary>
    public double EpisodeCompletionThreshold { get; set; } = 0.9;

    /// <summary>The usable threshold, falling back to the default when the section holds nonsense.</summary>
    public double CompletionThreshold =>
        EpisodeCompletionThreshold is > 0 and <= 1 ? EpisodeCompletionThreshold : 0.9;
}
