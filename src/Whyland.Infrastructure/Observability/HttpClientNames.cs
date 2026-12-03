namespace Whyland.Infrastructure.Observability;

/// <summary>
/// Named <see cref="System.Net.Http.HttpClient"/> registrations used across Infrastructure so all
/// outbound external service calls share connection pooling and slow-dependency instrumentation (s14.4.3).
/// </summary>
internal static class HttpClientNames
{
    internal const string ZarinPal = "Whyland.ZarinPal";
    internal const string ExternalVideo = "Whyland.ExternalVideo";
    internal const string RemoteImages = "Whyland.RemoteImages";
}
