namespace Whyland.Application.Common.Options;

/// <summary>
/// Thresholds that decide when an operation counts as slow (s14.4.3).
/// </summary>
/// <remarks>
/// Bound from the <c>Observability</c> configuration section, like the HTTP threshold the web layer
/// reads, so a slow operation is defined by configuration rather than by a constant in code.
/// </remarks>
public sealed class PerformanceOptions
{
    /// <summary>Name of the configuration section these options bind to.</summary>
    public const string SectionName = "Observability";

    /// <summary>
    /// Handler executions slower than this are logged at warning level and counted as a slow
    /// operation. Because every read and write goes through a handler, this is what makes a slow
    /// database query visible without instrumenting each repository.
    /// </summary>
    public int SlowHandlerThresholdMs { get; set; } = 500;
}
