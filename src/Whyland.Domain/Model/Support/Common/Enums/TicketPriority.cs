namespace Whyland.Domain.Model.Support.Common.Enums;

/// <summary>Priority level assigned to a support topic or copied/overridden onto a support ticket.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TicketPriority
{
    /// <summary>Low urgency request (general inquiries, minor profile or invoice questions).</summary>
    Low = 1,

    /// <summary>Standard support request.</summary>
    Normal = 2,

    /// <summary>High urgency request (payment settled without course enrollment, playback or sign-in blocker).</summary>
    High = 3
}
