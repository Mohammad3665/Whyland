using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Whyland.Infrastructure.Storage;

namespace Whyland.Infrastructure.HealthChecks;

/// <summary>Readiness probe for the local upload root.</summary>
/// <param name="environment">Resolves a relative root against the content root, like the storage adapter.</param>
/// <param name="options">The configured storage root.</param>
public sealed class StorageHealthCheck(
    IHostEnvironment environment,
    IOptions<LocalImageStorageOptions> options) : IHealthCheck
{
    /// <summary>File written and immediately removed to prove the directory is writable.</summary>
    private const string ProbeFileName = ".health-probe.tmp";

    /// <inheritdoc />
    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var rootPath = Path.IsPathRooted(options.Value.RootPath)
            ? Path.GetFullPath(options.Value.RootPath)
            : Path.GetFullPath(Path.Combine(environment.ContentRootPath, options.Value.RootPath));

        try
        {
            // A fresh installation (or a brand-new volume) has no upload folder yet. The storage
            // adapter creates it on the first save, so the probe does exactly the same thing: what it
            // has to prove is that the application may create and write there, not that someone
            // already did.
            if (!Directory.Exists(rootPath))
                Directory.CreateDirectory(rootPath);

            var probePath = Path.Combine(rootPath, ProbeFileName);

            using (var probe = new FileStream(probePath, FileMode.Create, FileAccess.Write, FileShare.None, 1))
            {
                probe.WriteByte(0);
            }

            File.Delete(probePath);

            return Task.FromResult(HealthCheckResult.Healthy($"The upload directory '{rootPath}' is writable."));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return Task.FromResult(
                HealthCheckResult.Unhealthy($"The upload directory '{rootPath}' is not writable.", exception));
        }
    }
}
