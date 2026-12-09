using System.Globalization;
using Whyland.Infrastructure.Persistence.Queries;
using Whyland.Shared.Dtos.Support;
using TicketAttachmentEntity = Whyland.Domain.Model.Support.TicketAttachment.Entities.TicketAttachment;
using TicketDepartmentEntity = Whyland.Domain.Model.Support.TicketDepartment.Entities.TicketDepartment;
using TicketEntity = Whyland.Domain.Model.Support.Ticket.Entities.Ticket;
using TicketMessageEntity = Whyland.Domain.Model.Support.TicketMessage.Entities.TicketMessage;
using TicketTopicEntity = Whyland.Domain.Model.Support.TicketTopic.Entities.TicketTopic;
using UserEntity = Whyland.Domain.Model.Identity.User.Entities.User;

namespace Whyland.Infrastructure.Persistence.Repositories.Support.Ticket;

/// <summary>Dapper-backed read repository for customer and admin ticket pages, protected attachment authorization, and unread badge counts.</summary>
public sealed class TicketQueryRepository(NpgsqlDataSource dataSource) : ITicketQueryRepository
{
    private const string Support = SchemaConstants.Support;
    private const string Identity = SchemaConstants.Identity;
    private const string SupportTeamDisplayName = "پشتیبانی وایلند";

    private const string UserAlias = "u";
    private const string DepartmentAlias = "d";
    private const string TopicAlias = "tp";
    private const string MessageAlias = "m";
    private const string AttachmentAlias = "a";
    private const string TicketAlias = "t";
    private const string DeletedByAlias = "du";

    private const string CustomerNameColumn = $"""trim({UserAlias}."FirstName" || ' ' || {UserAlias}."LastName")""";

    /// <summary>The customer list order: answered first, then awaiting staff, then closed; newest activity first inside each group.</summary>
    private static readonly string CustomerOrder =
        $"""
        CASE WHEN {DapperFluentQueryBuilder<TicketEntity>.RootColumn(nameof(TicketEntity.Status))} = {(int)TicketStatus.Answered} THEN 0
             WHEN {DapperFluentQueryBuilder<TicketEntity>.RootColumn(nameof(TicketEntity.Status))} IN ({(int)TicketStatus.Open}, {(int)TicketStatus.CustomerReplied}) THEN 1
             ELSE 2 END ASC,
        {DapperFluentQueryBuilder<TicketEntity>.RootColumn(nameof(TicketEntity.LastMessageAt))} DESC,
        {DapperFluentQueryBuilder<TicketEntity>.RootColumn(nameof(TicketEntity.Number))} DESC
        """;

    /// <summary>The admin inbox list.</summary>
    private static readonly SqlDataTableSpec TableSpec = new(
        from: $"""
            {Support}."Tickets" t
            INNER JOIN {Identity}."Users" u ON u."Id" = t."UserId"
            INNER JOIN {Support}."TicketDepartments" d ON d."Id" = t."DepartmentId"
            INNER JOIN {Support}."TicketTopics" tp ON tp."Id" = t."TopicId"
            """,
        baseWhere: """t."IsDeleted" = FALSE""",
        defaultOrder: """
            CASE WHEN t."Status" IN (1, 3) THEN 0 WHEN t."Status" = 2 THEN 1 ELSE 2 END ASC,
            t."Priority" DESC,
            CASE WHEN t."Status" IN (1, 3) THEN extract(epoch FROM t."LastMessageAt") ELSE -extract(epoch FROM t."LastMessageAt") END ASC
            """,
        columns: SqlDataTableSpec.WithExtras(
            SqlDataTableSpec.ColumnsOf<TicketEntity>(
                "t",
                ["IsDeleted", "DeletedAt", "DeletedBy", "ClosedBy", "IsClosed", "IsAwaitingStaff", "IsAwaitingCustomer"]),
            [
                ("CustomerName", CustomerNameColumn, typeof(string)),
                ("CustomerPhone", $"""{UserAlias}."PhoneNumber" """, typeof(string)),
                ("DepartmentName", $"""{DepartmentAlias}."Name" """, typeof(string)),
                ("TopicTitle", $"""{TopicAlias}."Title" """, typeof(string)),
                ("NumberText", """t."Number"::text""", typeof(string)),
            ]),
        searchColumns: ["NumberText", "Subject", "CustomerName", "CustomerPhone", "DepartmentName", "TopicTitle"]);

    /// <inheritdoc />
    public async Task<PagedResult<ProfileTicketListItemDto>> GetForUserAsync(
        UserId userId,
        TicketStatus? status,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default)
    {
        var safePageSize = Math.Clamp(pageSize, 1, DapperFluentQueryBuilder<TicketEntity>.MaxPageSize);
        var requestedPage = Math.Max(1, pageNumber);

        var builder = DapperFluentQueryBuilder<TicketEntity>.Create($"{Support}.Tickets", x => x.Id)
            .Join<TicketDepartmentEntity>($"{Support}.TicketDepartments", x => x.DepartmentId, d => d.Id, DepartmentAlias)
            .Builder
            .Join<TicketTopicEntity>($"{Support}.TicketTopics", x => x.TopicId, tp => tp.Id, TopicAlias)
            .Builder
            .Where(x => x.UserId, userId.Value);

        if (status == TicketStatus.Open)
            builder.WhereIn(x => x.Status, [(int)TicketStatus.Open, (int)TicketStatus.CustomerReplied]);
        else if (status is { } selected)
            builder.Where(x => x.Status, (int)selected);

        var source = builder
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.Number)
            .Select(x => x.Subject)
            .SelectFrom<TicketDepartmentEntity>(d => d.Name, nameof(ProfileTicketListItemDto.DepartmentName))
            .SelectFrom<TicketTopicEntity>(tp => tp.Title, nameof(ProfileTicketListItemDto.TopicTitle))
            .Select(x => x.Status)
            .Select(x => x.LastMessageAt)
            .Select(x => x.CreatedAt)
            .DefaultOrder(CustomerOrder)
            .ToDataTableSource();

        var page = await ReadPageAsync<ProfileTicketListItemDto>(source, requestedPage, safePageSize, ct);

        var totalPages = Math.Max(1, (int)Math.Ceiling((double)page.RecordsFiltered / safePageSize));
        var actualPage = Math.Min(requestedPage, totalPages);

        // A page past the end is still clamped to the last one the list has, as it always was.
        if (actualPage != requestedPage && page.RecordsFiltered > 0)
            page = await ReadPageAsync<ProfileTicketListItemDto>(source, actualPage, safePageSize, ct);

        return new PagedResult<ProfileTicketListItemDto>(
            page.Data?.ToList() ?? [],
            actualPage,
            safePageSize,
            page.RecordsFiltered);
    }

    /// <inheritdoc />
    public async Task<ProfileTicketDetailsDto?> GetDetailsForUserAsync(
        UserId userId,
        TicketId ticketId,
        DateTime utcNow,
        int reopenWindowDays,
        CancellationToken ct = default)
    {
        var header = await DapperFluentQueryBuilder<TicketEntity>.Create($"{Support}.Tickets", x => x.Id)
            .Join<TicketDepartmentEntity>($"{Support}.TicketDepartments", x => x.DepartmentId, d => d.Id, DepartmentAlias)
            .Builder
            .Join<TicketTopicEntity>($"{Support}.TicketTopics", x => x.TopicId, tp => tp.Id, TopicAlias)
            .Builder
            .Where(x => x.Id, ticketId.Value)
            .Where(x => x.UserId, userId.Value)
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.Number)
            .Select(x => x.Subject)
            .SelectFrom<TicketDepartmentEntity>(d => d.Name, nameof(CustomerTicketHeaderRow.DepartmentName))
            .SelectFrom<TicketTopicEntity>(tp => tp.Title, nameof(CustomerTicketHeaderRow.TopicTitle))
            .Select(x => x.Status)
            .Select(x => x.CreatedAt)
            .Select(x => x.LastMessageAt)
            .Select(x => x.ClosedAt)
            .Limit(1)
            .GetFirstOrDefaultAsync<CustomerTicketHeaderRow>(dataSource, ct);

        if (header is null)
            return null;

        await using var conn = await dataSource.OpenConnectionAsync(ct);

        var messages = await LoadThreadMessagesAsync(conn, ticketId.Value, maskStaffIdentities: true, ct);
        var windowDays = Math.Max(0, reopenWindowDays);
        var canReply = header.Status != (int)TicketStatus.Closed
            || (header.ClosedAt is { } closedAt && windowDays > 0 && utcNow <= closedAt.AddDays(windowDays));

        return new ProfileTicketDetailsDto(
            header.Id,
            header.Number,
            header.Subject,
            header.DepartmentName,
            header.TopicTitle,
            header.Status,
            header.CreatedAt,
            header.LastMessageAt,
            header.ClosedAt,
            canReply,
            windowDays,
            messages);
    }

    /// <inheritdoc />
    public Task<DataTableResult<AdminTicketListItemDto>> GetForDataTableAsync(
        DataTableFilter filter,
        IReadOnlyList<FilterCondition>? conditions = null,
        CancellationToken ct = default) =>
        TableSpec.GetDataTableAsync<AdminTicketListItemDto>(dataSource, filter, conditions, ct);

    /// <inheritdoc />
    public Task<IReadOnlyList<TicketTrashItemDto>> GetDeletedAsync(CancellationToken ct = default) =>
        DapperFluentQueryBuilder<TicketEntity>.Create($"{Support}.Tickets", x => x.Id)
            .Join<UserEntity>($"{Identity}.Users", x => x.UserId, u => u.Id, UserAlias)
            .Builder
            .Join<TicketDepartmentEntity>($"{Support}.TicketDepartments", x => x.DepartmentId, d => d.Id, DepartmentAlias)
            .Builder
            .Join<TicketTopicEntity>($"{Support}.TicketTopics", x => x.TopicId, tp => tp.Id, TopicAlias)
            .Builder
            .LeftJoin<UserEntity>($"{Identity}.Users", x => x.DeletedBy, u => u.Id, DeletedByAlias)
            .Builder
            .Where(x => x.IsDeleted, true)
            .IgnoreQueryFilters()
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.Number)
            .Select(x => x.Subject)
            .SelectExpression(CustomerNameColumn, nameof(TicketTrashItemDto.CustomerName))
            .SelectFrom<TicketDepartmentEntity>(d => d.Name, nameof(TicketTrashItemDto.DepartmentName))
            .SelectFrom<TicketTopicEntity>(tp => tp.Title, nameof(TicketTrashItemDto.TopicTitle))
            .Select(x => x.Status)
            .Select(x => x.CreatedAt)
            .Select(x => x.DeletedAt)
            .SelectExpression(
                $"""CASE WHEN {DeletedByAlias}."Id" IS NULL THEN NULL ELSE trim({DeletedByAlias}."FirstName" || ' ' || {DeletedByAlias}."LastName") END""",
                nameof(TicketTrashItemDto.DeletedByName))
            .OrderBy(x => x.DeletedAt, true)
            .TieBreakBy(x => x.Number)
            .GetAllAsync<TicketTrashItemDto>(dataSource, ct);

    /// <inheritdoc />
    public async Task<AdminTicketDetailsDto?> GetAdminDetailsAsync(
        TicketId ticketId,
        CancellationToken ct = default)
    {
        var header = await DapperFluentQueryBuilder<TicketEntity>.Create($"{Support}.Tickets", x => x.Id)
            .Join<UserEntity>($"{Identity}.Users", x => x.UserId, u => u.Id, UserAlias)
            .Builder
            .Join<TicketDepartmentEntity>($"{Support}.TicketDepartments", x => x.DepartmentId, d => d.Id, DepartmentAlias)
            .Builder
            .Join<TicketTopicEntity>($"{Support}.TicketTopics", x => x.TopicId, tp => tp.Id, TopicAlias)
            .Builder
            .Where(x => x.Id, ticketId.Value)
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.Number)
            .Select(x => x.Subject)
            .Select(x => x.UserId)
            .SelectExpression(CustomerNameColumn, nameof(AdminTicketHeaderRow.CustomerName))
            .SelectFrom<UserEntity>(u => u.PhoneNumber, nameof(AdminTicketHeaderRow.CustomerPhone))
            .SelectFrom<UserEntity>(u => u.Email, nameof(AdminTicketHeaderRow.CustomerEmail))
            .Select(x => x.DepartmentId)
            .SelectFrom<TicketDepartmentEntity>(d => d.Name, nameof(AdminTicketHeaderRow.DepartmentName))
            .Select(x => x.TopicId)
            .SelectFrom<TicketTopicEntity>(tp => tp.Title, nameof(AdminTicketHeaderRow.TopicTitle))
            .Select(x => x.Priority)
            .Select(x => x.Status)
            .Select(x => x.CreatedAt)
            .Select(x => x.LastMessageAt)
            .Select(x => x.LastStaffReplyAt)
            .Select(x => x.ClosedAt)
            .Limit(1)
            .GetFirstOrDefaultAsync<AdminTicketHeaderRow>(dataSource, ct);

        if (header is null)
            return null;

        await using var conn = await dataSource.OpenConnectionAsync(ct);

        var messages = await LoadThreadMessagesAsync(conn, ticketId.Value, maskStaffIdentities: false, ct);

        return new AdminTicketDetailsDto(
            header.Id,
            header.Number,
            header.Subject,
            header.UserId,
            header.CustomerName,
            header.CustomerPhone,
            header.CustomerEmail,
            header.DepartmentId,
            header.DepartmentName,
            header.TopicId,
            header.TopicTitle,
            header.Priority,
            header.Status,
            header.CreatedAt,
            header.LastMessageAt,
            header.LastStaffReplyAt,
            header.ClosedAt,
            messages);
    }

    /// <inheritdoc />
    public Task<TicketAttachmentAccessDto?> GetAttachmentAccessAsync(
        TicketAttachmentId attachmentId,
        CancellationToken ct = default) =>
        DapperFluentQueryBuilder<TicketAttachmentEntity>.Create($"{Support}.TicketAttachments", x => x.Id)
            .Join<TicketMessageEntity>($"{Support}.TicketMessages", x => x.MessageId, m => m.Id, MessageAlias)
            .Builder
            .Join<TicketMessageEntity, TicketEntity>($"{Support}.Tickets", m => m.TicketId, t => t.Id, TicketAlias)
            .Builder
            .Where(x => x.Id, attachmentId.Value)
            .WhereFrom<TicketEntity>(t => t.IsDeleted, false)
            .ClearSelect()
            .Select(x => x.Id)
            .SelectFrom<TicketEntity>(t => t.Id, nameof(TicketAttachmentAccessDto.TicketId))
            .SelectFrom<TicketEntity>(t => t.UserId, nameof(TicketAttachmentAccessDto.TicketOwnerId))
            .Select(x => x.FileName)
            .Select(x => x.StoragePath)
            .Select(x => x.ContentType)
            .Select(x => x.Size)
            .Limit(1)
            .GetFirstOrDefaultAsync<TicketAttachmentAccessDto>(dataSource, ct);

    /// <inheritdoc />
    public async Task<int> CountAwaitingCustomerAsync(UserId userId, CancellationToken ct = default)
    {
        var page = await DapperFluentQueryBuilder<TicketEntity>.Create($"{Support}.Tickets", x => x.Id)
            .Where(x => x.UserId, userId.Value)
            .Where(x => x.Status, (int)TicketStatus.Answered)
            .Sortable(x => x.Id)
            .GetPagedAsync<CountProbeRow>(
                dataSource,
                new QueryRequest
                {
                    Page = 1,
                    Take = 1,
                    SortBy = nameof(TicketEntity.Id),
                },
                nameof(TicketEntity.Id),
                ct);

        return (int)page.TotalCount;
    }

    /// <inheritdoc />
    public async Task<int> CountAwaitingStaffAsync(CancellationToken ct = default)
    {
        var page = await DapperFluentQueryBuilder<TicketEntity>.Create($"{Support}.Tickets", x => x.Id)
            .WhereIn(x => x.Status, [(int)TicketStatus.Open, (int)TicketStatus.CustomerReplied])
            .Sortable(x => x.Id)
            .GetPagedAsync<CountProbeRow>(
                dataSource,
                new QueryRequest
                {
                    Page = 1,
                    Take = 1,
                    SortBy = nameof(TicketEntity.Id),
                },
                nameof(TicketEntity.Id),
                ct);

        return (int)page.TotalCount;
    }

    private Task<DataTableResult<T>> ReadPageAsync<T>(
        SqlDataTableSource source,
        int page,
        int pageSize,
        CancellationToken ct)
        where T : class =>
        source.RunAsync<T>(
            dataSource,
            new DataTableFilter
            {
                Start = ((page - 1) * pageSize).ToString(CultureInfo.InvariantCulture),
                Length = pageSize.ToString(CultureInfo.InvariantCulture),
            },
            null,
            ct);

    private static async Task<IReadOnlyList<TicketMessageItemDto>> LoadThreadMessagesAsync(
        NpgsqlConnection conn,
        Guid ticketId,
        bool maskStaffIdentities,
        CancellationToken ct)
    {
        var messageRows = await DapperFluentQueryBuilder<TicketMessageEntity>.Create(
                $"{Support}.TicketMessages",
                x => x.Id)
            .Join<UserEntity>($"{Identity}.Users", m => m.AuthorId, u => u.Id, UserAlias)
            .Builder
            .Where(x => x.TicketId, ticketId)
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.Type)
            .Select(x => x.IsStaff)
            .SelectExpression(CustomerNameColumn, nameof(MessageRow.RawAuthorName))
            .Select(x => x.Body)
            .Select(x => x.CreatedAt)
            .OrderBy(x => x.CreatedAt)
            .TieBreakBy(x => x.Id)
            .GetAllAsync<MessageRow>(conn, ct);

        if (messageRows.Count == 0)
            return [];

        var attachmentRows = await DapperFluentQueryBuilder<TicketAttachmentEntity>.Create(
                $"{Support}.TicketAttachments",
                x => x.Id)
            .Join<TicketMessageEntity>($"{Support}.TicketMessages", a => a.MessageId, m => m.Id, MessageAlias)
            .Builder
            .WhereFrom<TicketMessageEntity>(m => m.TicketId, ticketId)
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.MessageId)
            .Select(x => x.FileName)
            .Select(x => x.ContentType)
            .Select(x => x.Size)
            .OrderBy(x => x.Id)
            .GetAllAsync<AttachmentRow>(conn, ct);

        var attachmentsByMessage = attachmentRows
            .GroupBy(x => x.MessageId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<TicketAttachmentItemDto>)g
                    .Select(a => new TicketAttachmentItemDto(a.Id, a.FileName, a.ContentType, a.Size))
                    .ToList());

        var result = new List<TicketMessageItemDto>(messageRows.Count);
        foreach (var row in messageRows)
        {
            var displayName = maskStaffIdentities && row.IsStaff
                ? SupportTeamDisplayName
                : row.RawAuthorName;

            attachmentsByMessage.TryGetValue(row.Id, out var files);
            result.Add(new TicketMessageItemDto(
                row.Id,
                row.Type,
                row.IsStaff,
                displayName,
                row.Body,
                row.CreatedAt,
                files ?? []));
        }

        return result;
    }

    /// <summary>The row a counted read projects: only the key, so the statement stays a single column.</summary>
    /// <param name="Id">Ticket GUID.</param>
    private sealed record CountProbeRow(Guid Id);

    private sealed record CustomerTicketHeaderRow(
        Guid Id,
        long Number,
        string Subject,
        string DepartmentName,
        string TopicTitle,
        int Status,
        DateTime CreatedAt,
        DateTime LastMessageAt,
        DateTime? ClosedAt);

    private sealed record AdminTicketHeaderRow(
        Guid Id,
        long Number,
        string Subject,
        Guid UserId,
        string CustomerName,
        string? CustomerPhone,
        string? CustomerEmail,
        long DepartmentId,
        string DepartmentName,
        long TopicId,
        string TopicTitle,
        int Priority,
        int Status,
        DateTime CreatedAt,
        DateTime LastMessageAt,
        DateTime? LastStaffReplyAt,
        DateTime? ClosedAt);

    private sealed record MessageRow(
        long Id,
        int Type,
        bool IsStaff,
        string RawAuthorName,
        string Body,
        DateTime CreatedAt);

    private sealed record AttachmentRow(
        long Id,
        long MessageId,
        string FileName,
        string ContentType,
        long Size);
}
