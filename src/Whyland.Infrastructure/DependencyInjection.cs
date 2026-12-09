using Microsoft.Extensions.Options;
using StackExchange.Redis;
using Whyland.Application.Common.Abstractions.Caching;
using Whyland.Application.Common.Abstractions.Reporting;
using Whyland.Application.Common.Abstractions.Storage;
using Whyland.Application.Common.Abstractions.Video;
using Whyland.Application.Common.Interfaces.Localization;
using Whyland.Infrastructure.Localization;
using Whyland.Infrastructure.Observability;
using Whyland.Infrastructure.Payments;
using Whyland.Infrastructure.Reporting;
using Whyland.Infrastructure.Storage;
using Whyland.Infrastructure.Video;
using Whyland.Infrastructure.Persistence.Conventions;
using Whyland.Infrastructure.Persistence.Interceptors;
using Whyland.Infrastructure.Persistence.UnitOfWork;
using Whyland.Infrastructure.Redis;
using Whyland.Infrastructure.Services;
using Whyland.Sms.Provider.DependencyInjection;
using Whyland.Application.Common.Options;

namespace Whyland.Infrastructure;

/// <summary>Composition root for the Infrastructure layer. Registers persistence (EF Core + PostgreSQL), the Unit of Work, identity helpers, authorization handlers, and shared infrastructure services.</summary>
public static class DependencyInjection
{
    /// <summary>Registers the Infrastructure services: PostgreSQL persistence (EF Core), the Unit of Work implementation, identity helpers, and the password hasher.</summary>
    /// <param name="services">The service collection to populate.</param>
    /// <param name="configuration">The application configuration used to resolve the connection string.</param>
    /// <returns>The same <see cref="IServiceCollection"/> for chaining.</returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the required PostgreSQL connection string is missing from configuration.
    /// </exception>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString =
            configuration.GetConnectionString(StaticDataStore.PostgresConnectionStringName)
            ?? throw new InvalidOperationException(
                $"Connection string '{StaticDataStore.PostgresConnectionStringName}' is not configured. "
                    + "Add ConnectionStrings:Postgres to configuration."
            );

        // EF Core / PostgreSQL.
        services.AddDbContext<WhylandDbContext>((sp, options) =>
            options.UseNpgsql(
                connectionString,
                npgsqlOptions =>
                {
                    npgsqlOptions.MigrationsAssembly(typeof(DependencyInjection).Assembly.FullName);
                    npgsqlOptions.EnableRetryOnFailure(3);
                }
            )
            .AddInterceptors(sp.GetRequiredService<AuditableEntityInterceptor>())
        );

        // Unit of Work + transaction handling.
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IUnitOfWorkTransactionHandler, UnitOfWorkTransactionHandler>();

        // Identity helpers.
        services.AddSingleton<IPasswordHashService, BCryptPasswordHasher>();

        // Error wording, read from the localization resources embedded in this assembly. The catalog is
        // immutable once loaded, so one instance serves the whole process.
        services.AddSingleton<IErrorLocalizer, JsonErrorLocalizer>();

        services.AddScoped<ICodeGeneratorService, CodeGeneratorService>();

        // Image pipeline: options, the signature/decode validator and the local storage adapter.
        // The service is stateless apart from its concurrency gate, so one instance serves the process.
        services.Configure<LocalImageStorageOptions>(
            configuration.GetSection(LocalImageStorageOptions.SectionName));
        services.AddSingleton<ImageUploadValidator>();
        services.AddSingleton<IImageStorageService, LocalImageStorageService>();

        // Provider avatars are downloaded once and stored by that same pipeline, so a Google sign-in
        // is served its picture from this server instead of hotlinking Google's CDN.
        services.AddSingleton<IRemoteImageFetcher, RemoteImageFetcher>();

        // Protected media pipeline for episode videos and attachments: both adapters serialize their
        // writes through a per-process gate, so only the local implementation exists.
        services.Configure<EpisodeVideoOptions>(
            configuration.GetSection(EpisodeVideoOptions.SectionName));
        services.Configure<EpisodeAttachmentOptions>(
            configuration.GetSection(EpisodeAttachmentOptions.SectionName));
        services.Configure<SupportOptions>(
            configuration.GetSection(SupportOptions.SectionName));

        // The share of a video that counts as a finished episode is configuration driven.
        services.Configure<LearningOptions>(
            configuration.GetSection(LearningOptions.SectionName));
        services.AddSingleton<IVideoStorageService, LocalVideoStorageService>();
        services.AddSingleton<IAttachmentStorageService, LocalAttachmentStorageService>();
        services.AddSingleton<ITicketAttachmentStorageService, LocalTicketAttachmentStorageService>();

        // Slow-call tracking wraps every IHttpClientFactory client (SMS, ZarinPal, external video
        // metadata and provider avatar downloads) so threshold warnings and metrics cover all outbound calls.
        services.AddTransient<SlowExternalCallHandler>();
        services.ConfigureHttpClientDefaults(http =>
            http.AddHttpMessageHandler<SlowExternalCallHandler>());

        services.AddHttpClient(HttpClientNames.ExternalVideo, client =>
        {
            client.Timeout = TimeSpan.FromSeconds(8);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Whyland/1.0");
            client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
            client.DefaultRequestHeaders.Accept.ParseAdd("text/html");
        });

        services.AddHttpClient(HttpClientNames.RemoteImages, client =>
        {
            client.Timeout = TimeSpan.FromSeconds(8);
        });

        services.AddHttpClient(HttpClientNames.ZarinPal, client =>
        {
            client.Timeout = TimeSpan.FromSeconds(20);
        });

        services.AddSingleton<IExternalVideoMetadataService, ExternalVideoMetadataService>();

        // Slow SQL observer for both EF Core and Dapper via Npgsql's shared ActivitySource.
        services.AddHostedService<SlowDatabaseTelemetryService>();

        // Single-use registration tickets that bridge "verify code" → "complete registration".
        services.AddSingleton<IRegistrationTicketService, RegistrationTicketService>();

        services.AddSmsService(configuration);

        // Redis: carts, caching and the request budgets that rely on a shared counter. One
        // multiplexer serves the whole process. abortConnect=false keeps the site starting when the
        // cache is unreachable — a missing cache costs latency, never availability.
        services.Configure<RedisOptions>(configuration.GetSection(RedisOptions.SectionName));
        services.AddSingleton<IConnectionMultiplexer>(sp =>
        {
            var redisOptions = sp.GetRequiredService<IOptions<RedisOptions>>().Value;
            var redisConfiguration = ConfigurationOptions.Parse(redisOptions.ConnectionString);
            redisConfiguration.AbortOnConnectFail = false;
            redisConfiguration.ConnectTimeout = 5000;

            return ConnectionMultiplexer.Connect(redisConfiguration);
        });
        services.AddSingleton<ICacheService, RedisCacheService>();

        // The cart is a document per account in the same instance, but it is not a cache: its writes
        // are reported instead of swallowed, so it gets its own adapter.
        services.AddSingleton<ICartStore, RedisCartStore>();

        // Checkout: the pending window, background expiration worker, and the gateway selected by configuration.
        services.Configure<PaymentOptions>(configuration.GetSection(PaymentOptions.SectionName));
        AddPaymentGateway(services, configuration);
        services.AddHostedService<PendingOrderExpirationService>();

        // Invoice PDFs: one code-first renderer behind the Application port, so the Domain model stays
        // free of any reporting library.
        services.AddSingleton<IInvoiceRenderer, QuestPdfInvoiceRenderer>();

        // System clock abstraction (used by the audit interceptor for UTC stamps).
        services.AddSingleton(TimeProvider.System);

        // EF Core interceptors.
        services.AddScoped<AuditableEntityInterceptor>();

        // Shared Npgsql data source (singleton) for low-level PostgreSQL access.
        var dataSource = NpgsqlDataSource.Create(connectionString);
        services.AddSingleton(dataSource);

        // Dapper materializes entities too (the auth reads return the User aggregate), and an
        // entity key is a wrapped id, so the translation EF Core gets from its value converters has
        // to exist on this side as well. Process-wide and once, like the EF convention.
        DapperStronglyTypedIdHandlers.Register(typeof(FaqId).Assembly);

        return services;
    }

    /// <summary>Selects the payment gateway from the "Payment:Provider" setting: "ZarinPal" wires the provider's v4 API, anything else keeps the in-process simulator that must never run in production.</summary>
    /// <param name="services">The service collection to populate.</param>
    /// <param name="configuration">Application configuration holding the selected provider.</param>
    /// <returns>The same service collection, so registrations can be chained.</returns>
    private static IServiceCollection AddPaymentGateway(
        IServiceCollection services,
        IConfiguration configuration)
    {
        // The demo gateway is always available: the bank-gateway and SnappPay methods are displayed but
        // settled locally, while ZarinPal goes to the configured provider.
        services.AddSingleton<SimulatedPaymentGateway>();
        services.AddSingleton<IPaymentGatewaySelector, PaymentGatewaySelector>();

        if (string.Equals(configuration["Payment:Provider"], "ZarinPal", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton<IPaymentGateway, ZarinPalPaymentGateway>();
            return services;
        }

        services.AddSingleton<IPaymentGateway>(sp => sp.GetRequiredService<SimulatedPaymentGateway>());
        return services;
    }

    /// <summary>Selects the SMS implementation from the "Sms:Provider" setting: "WhylandSms" wires the HTTP client for the standalone SMS service, anything else keeps the development stub.</summary>
    /// <param name="services">The services.</param>
    /// <param name="configuration">The configuration.</param>
    /// <returns>The same service collection, so registrations can be chained.</returns>
    private static IServiceCollection AddSmsService(this IServiceCollection services, IConfiguration configuration)
    {
        if (string.Equals(configuration["Sms:Provider"], "WhylandSms", StringComparison.OrdinalIgnoreCase))
        {
            services.AddWhylandSmsProvider(configuration);
            services.AddScoped<ISmsService, WhylandSmsService>();
            return services;
        }

        return services.AddScoped<ISmsService, StubSmsService>();
    }
}
