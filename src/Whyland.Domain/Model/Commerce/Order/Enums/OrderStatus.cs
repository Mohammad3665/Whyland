namespace Whyland.Domain.Model.Commerce.Order.Enums;

/// <summary>Order lifecycle status. Transitions are controlled by application business rules only.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum OrderStatus
{
    /// <summary>Awaiting payment; expires after the configured pending duration.</summary>
    Pending = 0,

    /// <summary>Payment succeeded; course access has been granted.</summary>
    Paid = 1,

    /// <summary>Cancelled by the user/business rules (e.g. pending-order expiration).</summary>
    Cancelled = 2,

    /// <summary>Payment failed.</summary>
    Failed = 3
}
