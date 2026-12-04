namespace Whyland.Application.Features.Admin.Commerce.Orders.Queries.GetDetails;

/// <summary>Query behind the order-details modal of the admin list: one order with its customer, its lines and its latest payment attempt.</summary>
/// <param name="OrderId">The order the modal is showing.</param>
public sealed record GetOrderDetailsQuery(OrderId OrderId) : IQuery<AdminOrderDetailsDto>;
