namespace Whyland.Shared.Dtos.Admin.Dashboard;

/// <summary>
/// Aggregate statistics rendered in the top six KPI cards on the admin dashboard.
/// </summary>
/// <param name="TotalUsers">Total registered user accounts.</param>
/// <param name="NewUsersCount">Accounts created within the last 30 days.</param>
/// <param name="TotalCourses">Total non-deleted courses in the catalog.</param>
/// <param name="PublishedCoursesCount">Currently published courses visible on the storefront.</param>
/// <param name="TotalOrders">Total non-deleted orders across all statuses.</param>
/// <param name="NewOrdersCount">Orders placed within the last 30 days.</param>
/// <param name="TotalRevenue">Cumulative revenue in Toman across all paid orders.</param>
/// <param name="SuccessfulPaymentsCount">Total payment attempts settled successfully.</param>
/// <param name="FailedPaymentsCount">Total payment attempts marked as failed.</param>
public sealed record AdminDashboardStatsDto(
    int TotalUsers,
    int NewUsersCount,
    int TotalCourses,
    int PublishedCoursesCount,
    int TotalOrders,
    int NewOrdersCount,
    decimal TotalRevenue,
    int SuccessfulPaymentsCount,
    int FailedPaymentsCount);

/// <summary>
/// One Persian calendar (Jalali) month bucket for the admin dashboard sales area chart.
/// </summary>
/// <param name="MonthLabel">Localized Persian month name (plus year suffix when spanning years).</param>
/// <param name="Revenue">Total paid revenue in Toman recorded during this Jalali month.</param>
public sealed record AdminDashboardMonthlySalesDto(
    string MonthLabel,
    decimal Revenue);

/// <summary>
/// Summary row for a recent order displayed on the admin dashboard.
/// </summary>
/// <param name="Id">Unique order identifier used to format the order number.</param>
/// <param name="CustomerName">Full display name of the purchasing customer.</param>
/// <param name="CustomerEmail">Customer e-mail address, when available.</param>
/// <param name="CustomerAvatarUrl">Public URL for the customer avatar, or null for initial badge fallback.</param>
/// <param name="TotalAmount">Payable order total in Toman.</param>
/// <param name="Status">Stored integer value of <c>OrderStatus</c>.</param>
/// <param name="CreatedAt">UTC timestamp when the order was created.</param>
public sealed record AdminDashboardOrderItemDto(
    Guid Id,
    string CustomerName,
    string? CustomerEmail,
    string? CustomerAvatarUrl,
    decimal TotalAmount,
    int Status,
    DateTime CreatedAt);

/// <summary>
/// Summary row for a recently registered user displayed on the admin dashboard.
/// </summary>
/// <param name="Id">Unique user identifier.</param>
/// <param name="FullName">Combined first and last name of the user.</param>
/// <param name="Email">User e-mail address or phone fallback when absent.</param>
/// <param name="AvatarUrl">Public URL for the user's avatar, or null for initial badge fallback.</param>
/// <param name="IsActive">Whether the user account is currently enabled.</param>
/// <param name="CreatedAt">UTC timestamp when the account was registered.</param>
public sealed record AdminDashboardUserItemDto(
    Guid Id,
    string FullName,
    string? Email,
    string? AvatarUrl,
    bool IsActive,
    DateTime CreatedAt);

/// <summary>
/// Complete payload rendered by the admin panel home dashboard page.
/// </summary>
/// <param name="Stats">Top-row KPI metrics and counters.</param>
/// <param name="MonthlySales">Chronological six-month Jalali sales series.</param>
/// <param name="LatestOrders">Most recent customer orders (up to five).</param>
/// <param name="LatestUsers">Most recently registered users (up to five).</param>
public sealed record AdminDashboardDto(
    AdminDashboardStatsDto Stats,
    IReadOnlyList<AdminDashboardMonthlySalesDto> MonthlySales,
    IReadOnlyList<AdminDashboardOrderItemDto> LatestOrders,
    IReadOnlyList<AdminDashboardUserItemDto> LatestUsers);
