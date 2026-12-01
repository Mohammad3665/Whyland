using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Whyland.Application.Common.Options;
using Whyland.Infrastructure.Common.Extensions;
using Whyland.Infrastructure.Persistence.Seeders;

namespace Whyland.Infrastructure.Persistence;

/// <summary>
/// Initializes the database with migrations, required system data, and optional JSON sample data.
/// The production database migration strategy must not rely on manual database editing (s3.8).
/// </summary>
public static class DatabaseInitializer
{
    /// <summary>
    /// Applies pending migrations, seeds core authorization/configuration records, and executes
    /// optional JSON sample data seeding when enabled via <see cref="DataSeedingOptions"/>.
    /// Safe to call repeatedly: migrations and all seeders are idempotent.
    /// </summary>
    /// <param name="serviceProvider">The service provider (typically the app's root provider).</param>
    /// <returns>A task representing the asynchronous initialization work.</returns>
    public static async Task InitializeDatabaseAsync(this IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();

        var context = scope.ServiceProvider.GetRequiredService<WhylandDbContext>();

        scope.ServiceProvider.ApplyMigrations();

        // The super admin account is seeded from configuration so rotating its number or password
        // never means editing code.
        var admin = scope.ServiceProvider.GetRequiredService<IOptions<AdminAccountOptions>>().Value;
        var seeding = scope.ServiceProvider.GetRequiredService<IOptions<DataSeedingOptions>>().Value;
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHashService>();
        var environment = scope.ServiceProvider.GetRequiredService<IHostEnvironment>();
        var logger = scope.ServiceProvider
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger(nameof(InfrastructureSeeder));

        await context.SeedDatabaseAsync(admin, logger);
        await context.SeedSampleDataAsync(seeding, passwordHasher, environment, logger);
    }
}
