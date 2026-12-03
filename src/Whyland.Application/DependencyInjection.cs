using Whyland.Application.Common.Behaviors;
using Whyland.Application.Common.Abstractions.CQRS.Dispatchers;
using Whyland.Application.Features.Commerce.Cart;
using Whyland.Application.Features.Commerce.Checkout.Services;

namespace Whyland.Application;

/// <summary>
/// Registers application layer services with dependency injection.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Adds application layer services including mapping, MediatR, and validation.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The configured service collection.</returns>
    /// <remarks>
    /// Registers Mapster for object mapping, MediatR with logging pipeline behavior,
    /// and configures FluentValidation for request validation.
    /// </remarks>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Pipeline behaviors. LoggingBehavior is registered exactly once (outermost)
        // to avoid duplicate log entries; ValidationBehavior then returns validation
        // failures as failure results without reaching the handler.
        // ErrorLocalizationBehavior sits above the validator so a validation failure is described too —
        // ValidationBehavior short-circuits the pipeline, and anything registered below it never runs.
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        // Measures the request behind the log line and reports only what crossed the configured
        // slow threshold (s14.4.3).
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(PerformanceBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ErrorLocalizationBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        // ValidationBehavior only validates what DI can hand it, so without this registration every
        // command would reach its handler unvalidated.
        services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly());
        });

        // Facade over MediatR for the outer layers (e.g. Razor Pages).
        services.AddScoped<IDispatcher, MediatRDispatcher>();

        // Prices a cart the one way the cart page and the checkout both use, so the two pages cannot
        // disagree about a total, and so the order is built from the same numbers the customer saw.
        services.AddScoped<CartPricing>();

        // Sweeps unpaid orders past their expiration deadline and frees their coupon reservations (s9.6.1).
        services.AddScoped<PendingOrderExpirationProcessor>();

        return services;
    }
}
