using Serilog.Sinks.OpenTelemetry;
using Whyland.Application.Common.Mappings;
using Whyland.Web.Common.Options;

namespace Whyland.Web;

/// <summary>
/// Composition root of the web host: builds the WebApplication with the
/// admin Razor Pages root, application services and Serilog logging.
/// </summary>
public class StartupHost
{
    /// <summary>
    /// Creates the application builder, registers Razor Pages (rooted at
    /// /Areas/Admin/Pages), mapping, application services, rate limiting,
    /// observability and Serilog, then builds and returns the WebApplication.
    /// </summary>
    /// <param name="args">Command-line arguments forwarded to the host builder.</param>
    public static WebApplication Build(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddRazorPages(options =>
        {
            // The pages are routed as an area (/Admin/Users), so the gate has to be an area
            // convention: AuthorizeFolder("/") is matched against a folder path and never bites here,
            // which left every admin page anonymous.
            options.Conventions.AuthorizeAreaFolder("Admin", "/", "AdminPanelAccess");
        }).WithRazorPagesRoot("/Areas/Admin/Pages");
        builder.Services.AddControllersWithViews();
        builder.Services.AddMapping();

        // Kestrel's default body limit (30 MB) is below the configured video ceiling; the form limit
        // is raised in the same place, from the same configuration.
        var maxUploadBytes = Whyland.Web.Common.Extensions.ServiceCollectionExtensions
            .MaxUploadBytes(builder.Configuration);
        builder.WebHost.ConfigureKestrel(options =>
        {
            options.Limits.MaxRequestBodySize = maxUploadBytes;
            // The default "Server: Kestrel" header only tells an attacker which stack to target.
            options.AddServerHeader = false;
        });

        builder.Services.AddApplicationServices(builder.Configuration, builder.Environment);
        builder.Services.AddWhylandRateLimiting(builder.Configuration);
        builder.AddWhylandObservability();

        // The observability endpoints are read once here: Serilog is configured before the container
        // exists, so it cannot ask for the bound options the way the OTel registration does.
        var observability = builder.Configuration
            .GetSection(ObservabilityOptions.SectionName)
            .Get<ObservabilityOptions>() ?? new ObservabilityOptions();

        builder.Host.UseSerilog(
            (context, services, logger) =>
            {
                logger
                    .ReadFrom.Configuration(context.Configuration)
                    .ReadFrom.Services(services)
                    .Enrich.FromLogContext();

                // Ships the same structured events over OTLP when a collector is configured; Alloy
                // forwards them to Loki and enriches them with the trace context of the request that
                // produced them (s14.1, s14.3). Without an endpoint the developer keeps the console
                // and file sinks only.
                if (!string.IsNullOrWhiteSpace(observability.OtlpEndpoint))
                {
                    logger.WriteTo.OpenTelemetry(options =>
                    {
                        options.Endpoint = observability.OtlpEndpoint;
                        options.Protocol = OtlpProtocol.Grpc;

                        // The resource identifies the stream in Loki; the environment keeps a local
                        // run distinguishable from a deployment in the same Grafana.
                        options.ResourceAttributes = new Dictionary<string, object>
                        {
                            ["service.name"] = observability.ServiceName,
                            ["deployment.environment"] = context.HostingEnvironment.EnvironmentName,
                        };
                    });
                }
            }
        );

        return builder.Build();
    }
}
