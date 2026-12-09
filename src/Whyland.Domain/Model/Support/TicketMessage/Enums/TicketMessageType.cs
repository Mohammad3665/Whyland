namespace Whyland.Domain.Model.Support.TicketMessage.Enums;

/// <summary>Distinguishes normal conversation replies from system timeline notices inside a ticket thread.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TicketMessageType
{
    /// <summary>A conversation message written by the customer or a support agent.</summary>
    Reply = 1,

    /// <summary>A system-generated timeline event (such as department transfer) rendered as a centered notice.</summary>
    System = 2
}
