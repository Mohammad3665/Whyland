namespace Whyland.Application.Features.Profile.Queries.GetPayments;

/// <summary>
/// Query that returns the signed-in account's payments, for the «تاریخچه پرداخت‌ها» page.
/// </summary>
/// <param name="UserId">The account whose payments are read.</param>
public sealed record GetProfilePaymentsQuery(UserId UserId) : IQuery<IReadOnlyList<ProfilePaymentItemDto>>;
