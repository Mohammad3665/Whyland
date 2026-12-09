using Whyland.Application.Common.Helpers;

namespace Whyland.Application.Features.Admin.Support.Tickets;

/// <summary>Handles <see cref="GetTicketFilterFieldsQuery"/>.</summary>
public sealed class GetTicketFilterFieldsQueryHandler
    : IQueryHandler<GetTicketFilterFieldsQuery, IReadOnlyList<FilterFieldDto>>
{
    private static readonly Dictionary<string, string> Labels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Number"] = "شماره تیکت",
        ["Subject"] = "عنوان تیکت",
        ["Priority"] = "اولویت",
        ["Status"] = "وضعیت",
        ["LastMessageAt"] = "آخرین فعالیت",
        ["LastStaffReplyAt"] = "آخرین پاسخ پشتیبانی",
        ["ClosedAt"] = "زمان بسته‌شدن",
        ["CreatedAt"] = "تاریخ ایجاد",
        ["UpdatedAt"] = "آخرین ویرایش",
        ["CustomerName"] = "نام کاربر",
        ["CustomerPhone"] = "شماره موبایل",
        ["DepartmentName"] = "نام دپارتمان",
        ["TopicTitle"] = "عنوان موضوع",
    };

    private static readonly string[] Hidden =
    [
        "Id",
        "UserId",
        "DepartmentId",
        "TopicId",
        "ClosedBy",
        "IsClosed",
        "IsAwaitingStaff",
        "IsAwaitingCustomer",
        "IsDeleted",
        "DeletedAt",
        "DeletedBy",
    ];

    /// <inheritdoc />
    public Task<Result<IReadOnlyList<FilterFieldDto>>> Handle(
        GetTicketFilterFieldsQuery query,
        CancellationToken ct)
    {
        var described = FilterFieldCatalog
            .Describe(typeof(Ticket), Labels, Hidden)
            .ToList();

        // Surface the joined human-readable fields right after Subject & Number so operators filter
        // by customer name, phone, department name, and topic title instead of raw database keys.
        var insertIndex = Math.Min(2, described.Count);
        described.InsertRange(
            insertIndex,
            [
                new FilterFieldDto("CustomerName", Labels["CustomerName"], "string", FilterFieldCatalog.Text),
                new FilterFieldDto("CustomerPhone", Labels["CustomerPhone"], "string", FilterFieldCatalog.Text),
                new FilterFieldDto("DepartmentName", Labels["DepartmentName"], "string", FilterFieldCatalog.Text),
                new FilterFieldDto("TopicTitle", Labels["TopicTitle"], "string", FilterFieldCatalog.Text),
            ]);

        return Task.FromResult(Result<IReadOnlyList<FilterFieldDto>>.Success(described));
    }
}
