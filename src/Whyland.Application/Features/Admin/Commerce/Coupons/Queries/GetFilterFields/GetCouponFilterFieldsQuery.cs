namespace Whyland.Application.Features.Admin.Commerce.Coupons.Queries.GetFilterFields;

/// <summary>Query that returns the fields the admin coupon list's generic filter picker offers.</summary>
public sealed record GetCouponFilterFieldsQuery : IQuery<IReadOnlyList<FilterFieldDto>>;
