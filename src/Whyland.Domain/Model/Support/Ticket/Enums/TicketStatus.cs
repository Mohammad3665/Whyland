namespace Whyland.Domain.Model.Support.Ticket.Enums;

/// <summary>Lifecycle status of a support ticket. Transitions are enforced strictly by the <c>Ticket</c> aggregate.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TicketStatus
{
    /// <summary>Newly opened by the customer and awaiting the first staff response.</summary>
    Open = 1,

    /// <summary>Answered by support staff; awaiting customer review or follow-up.</summary>
    Answered = 2,

    /// <summary>Replied to (or reopened within the 7-day window) by the customer; awaiting staff response.</summary>
    CustomerReplied = 3,

    /// <summary>Closed by the customer or staff; may only be reopened by the customer within the configured window.</summary>
    Closed = 4
}
