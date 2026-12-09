using Microsoft.AspNetCore.SignalR;
using Whyland.Application.Common.Abstractions.Support;
using Whyland.Application.Common.Abstractions.UnitOfWork;
using Whyland.Domain.Model.Identity.User.Identifiers;
using Whyland.Domain.Model.Support.Common.Enums;
using Whyland.Domain.Model.Support.Ticket.Identifiers;
using Whyland.Shared.Dtos.Support;

namespace Whyland.Web.Common.Support;

/// <summary>SignalR adapter implementing <see cref="ITicketNotifier"/>; runs strictly after database commits and isolates transient transport failures from business outcomes.</summary>
public sealed class SignalRTicketNotifier(
    IHubContext<SupportHub> hubContext,
    IUnitOfWork unitOfWork,
    ILogger<SignalRTicketNotifier> logger) : ITicketNotifier
{
    /// <inheritdoc />
    public async Task NotifyTicketCreatedAsync(
        TicketId ticketId,
        UserId ownerUserId,
        long number,
        string subject,
        string departmentName,
        string topicTitle,
        TicketPriority priority,
        CancellationToken ct = default)
    {
        try
        {
            var awaitingStaff = await unitOfWork.TicketQueryRepository.CountAwaitingStaffAsync(ct);

            await hubContext.Clients
                .Group(SupportHub.SupportStaffGroup)
                .SendAsync(
                    "SupportInboxUpdated",
                    new
                    {
                        ticketId = ticketId.Value,
                        number,
                        subject,
                        departmentName,
                        topicTitle,
                        priority = (int)priority,
                    },
                    ct);

            await hubContext.Clients
                .Group(SupportHub.SupportStaffGroup)
                .SendAsync("SupportStaffBadgeUpdated", awaitingStaff, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "SignalR notification failed after creating ticket {TicketId}.", ticketId.Value);
        }
    }

    /// <inheritdoc />
    public async Task NotifyMessageAddedAsync(
        UserId ownerUserId,
        TicketThreadMessagePushDto customerPayload,
        TicketThreadMessagePushDto staffPayload,
        CancellationToken ct = default)
    {
        try
        {
            await hubContext.Clients
                .Groups(
                    SupportHub.CustomerTicketGroup(customerPayload.TicketId),
                    SupportHub.UserGroup(ownerUserId.Value))
                .SendAsync("TicketMessageReceived", customerPayload, ct);

            await hubContext.Clients
                .Group(SupportHub.StaffTicketGroup(staffPayload.TicketId))
                .SendAsync("TicketMessageReceived", staffPayload, ct);

            await hubContext.Clients
                .Group(SupportHub.SupportStaffGroup)
                .SendAsync("SupportInboxUpdated", new { ticketId = staffPayload.TicketId }, ct);

            await BroadcastBadgesAsync(ownerUserId, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "SignalR notification failed after appending message on ticket {TicketId}.", staffPayload.TicketId);
        }
    }

    /// <inheritdoc />
    public async Task NotifyTicketStateChangedAsync(
        UserId ownerUserId,
        TicketStateChangedPushDto statePayload,
        CancellationToken ct = default)
    {
        try
        {
            await hubContext.Clients
                .Groups(
                    SupportHub.CustomerTicketGroup(statePayload.TicketId),
                    SupportHub.StaffTicketGroup(statePayload.TicketId),
                    SupportHub.UserGroup(ownerUserId.Value))
                .SendAsync("TicketStateChanged", statePayload, ct);

            await hubContext.Clients
                .Group(SupportHub.SupportStaffGroup)
                .SendAsync("SupportInboxUpdated", new { ticketId = statePayload.TicketId }, ct);

            await BroadcastBadgesAsync(ownerUserId, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "SignalR notification failed after state change on ticket {TicketId}.", statePayload.TicketId);
        }
    }

    private async Task BroadcastBadgesAsync(UserId ownerUserId, CancellationToken ct)
    {
        var customerCount = await unitOfWork.TicketQueryRepository.CountAwaitingCustomerAsync(ownerUserId, ct);
        var staffCount = await unitOfWork.TicketQueryRepository.CountAwaitingStaffAsync(ct);

        await hubContext.Clients
            .Group(SupportHub.UserGroup(ownerUserId.Value))
            .SendAsync("CustomerTicketBadgeUpdated", customerCount, ct);

        await hubContext.Clients
            .Group(SupportHub.SupportStaffGroup)
            .SendAsync("SupportStaffBadgeUpdated", staffCount, ct);
    }
}
