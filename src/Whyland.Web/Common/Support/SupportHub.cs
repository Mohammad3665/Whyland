using Microsoft.AspNetCore.SignalR;
using Whyland.Application.Common.Abstractions.UnitOfWork;
using Whyland.Domain.Model.Support.Ticket.Identifiers;
using Whyland.Web.Common.Identity.Constants;

namespace Whyland.Web.Common.Support;

/// <summary>Cookie-authenticated SignalR hub delivering real-time support ticket replies, transfer notices, inbox refreshes, and unread badge counters.</summary>
[Authorize]
public sealed class SupportHub(
    IUnitOfWork unitOfWork,
    IAuthorizationService authorizationService) : Hub
{
    /// <summary>Hub group receiving staff inbox refreshes and awaiting-staff badge updates.</summary>
    public const string SupportStaffGroup = "support-staff";

    /// <summary>Builds the private group name for a customer's badge notifications.</summary>
    /// <param name="userId">Customer identifier.</param>
    public static string UserGroup(Guid userId) => $"user:{userId:D}";

    /// <summary>Builds the ticket thread group receiving customer-masked messages.</summary>
    /// <param name="ticketId">Ticket GUID.</param>
    public static string CustomerTicketGroup(Guid ticketId) => $"ticket:{ticketId:D}:customer";

    /// <summary>Builds the ticket thread group receiving unmasked staff messages.</summary>
    /// <param name="ticketId">Ticket GUID.</param>
    public static string StaffTicketGroup(Guid ticketId) => $"ticket:{ticketId:D}:staff";

    /// <inheritdoc />
    public override async Task OnConnectedAsync()
    {
        if (IsStaffClientRequest() && await IsSupportStaffAsync())
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, SupportStaffGroup);
        }
        else if (TryGetUserId(out var userId))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(userId));
        }

        await base.OnConnectedAsync();
    }

    /// <summary>Subscribes the caller to live updates of one ticket thread after verifying ticket ownership or <c>ticket.view</c> permission.</summary>
    /// <param name="ticketId">Ticket GUID to join.</param>
    public async Task JoinTicketThread(Guid ticketId)
    {
        if (ticketId == Guid.Empty)
            return;

        if (IsStaffClientRequest() && await IsSupportStaffAsync())
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, StaffTicketGroup(ticketId));
            return;
        }

        if (!TryGetUserId(out var userId))
            return;

        var ticket = await unitOfWork.TicketQueryRepository.GetAdminDetailsAsync(TicketId.From(ticketId));
        if (ticket is not null && ticket.UserId == userId)
            await Groups.AddToGroupAsync(Context.ConnectionId, CustomerTicketGroup(ticketId));
    }

    /// <summary>Unsubscribes the caller from a ticket thread group.</summary>
    /// <param name="ticketId">Ticket GUID to leave.</param>
    public async Task LeaveTicketThread(Guid ticketId)
    {
        if (ticketId == Guid.Empty)
            return;

        await Groups.RemoveFromGroupAsync(Context.ConnectionId, CustomerTicketGroup(ticketId));
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, StaffTicketGroup(ticketId));
    }

    private bool IsStaffClientRequest() =>
        string.Equals(
            Context.GetHttpContext()?.Request.Query["role"].ToString(),
            "staff",
            StringComparison.OrdinalIgnoreCase);

    private async Task<bool> IsSupportStaffAsync() =>
        Context.User is { Identity.IsAuthenticated: true } principal
        && (await authorizationService.AuthorizeAsync(principal, null, Permissions.Tickets.View)).Succeeded;

    private bool TryGetUserId(out Guid userId)
    {
        var raw = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out userId);
    }
}
