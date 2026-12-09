using Whyland.Application.Common.Abstractions.Support;
using Whyland.Infrastructure.Identity.Handlers;
using Whyland.Web.Common.Identity.Providers;
using Whyland.Web.Common.Identity.Services;
using Whyland.Web.Common.Settings;
using Whyland.Web.Common.Support;

namespace Whyland.Web;

/// <summary>Composition root for the Presentation layer. Registers presentation-only services such as the dynamic permission-based authorization policy provider and the permission authorization handler.</summary>
public static class DependencyInjection
{
    /// <summary>Registers presentation-layer services: authorization handlers and the dynamic permission-based policy provider.</summary>
    /// <param name="services">The services.</param>
    /// <returns>The same service collection, so registrations can be chained.</returns>
    public static IServiceCollection AddPresentation(this IServiceCollection services)
    {
        // Authorization: dynamic permission-based policies.
        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<CurrentUserMenuService>();
        services.AddScoped<SiteContextService>();
        services.AddSignalR();
        services.AddScoped<ITicketNotifier, SignalRTicketNotifier>();

        return services;
    }
}
