using Microsoft.AspNetCore.SignalR;

namespace Whyland.Sms.Hubs;

/// <summary>One-way feed for the dashboard: the server pushes, the browser never sends.</summary>
[Authorize(AuthenticationSchemes = PanelAuthentication.Scheme, Policy = PanelAuthentication.Policy)]
public sealed class SmsPanelHub : Hub
{
    /// <summary>Name of the event carrying one newly stored message.</summary>
    public const string MessageStoredEvent = "MessageStored";
}
