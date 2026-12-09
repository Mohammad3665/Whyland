namespace Whyland.Application.Features.Admin.Support.Tickets;

/// <summary>Returns a DataTable page of live support tickets for the admin inbox.</summary>
/// <param name="Filter">DataTable paging, sort, and search options.</param>
/// <param name="Conditions">Optional generic filter conditions.</param>
public sealed record GetTicketsForDataTableQuery(
    DataTableFilter Filter,
    IReadOnlyList<FilterCondition>? Conditions = null) : IQuery<DataTableResult<AdminTicketListItemDto>>;
