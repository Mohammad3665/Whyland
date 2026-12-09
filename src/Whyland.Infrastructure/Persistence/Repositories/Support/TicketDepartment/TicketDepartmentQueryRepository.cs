using Whyland.Infrastructure.Persistence.Queries;
using Whyland.Shared.Dtos.Support;
using TicketDepartmentEntity = Whyland.Domain.Model.Support.TicketDepartment.Entities.TicketDepartment;
using TicketEntity = Whyland.Domain.Model.Support.Ticket.Entities.Ticket;
using TicketTopicEntity = Whyland.Domain.Model.Support.TicketTopic.Entities.TicketTopic;
using UserEntity = Whyland.Domain.Model.Identity.User.Entities.User;

namespace Whyland.Infrastructure.Persistence.Repositories.Support.TicketDepartment;

/// <summary>Dapper-backed read repository for support departments and active department/topic option trees.</summary>
public sealed class TicketDepartmentQueryRepository(NpgsqlDataSource dataSource) : ITicketDepartmentQueryRepository
{
    private const string Support = SchemaConstants.Support;
    private const string Identity = SchemaConstants.Identity;
    private const string DepartmentAlias = "d";
    private const string TopicAlias = "tp";
    private const string DeletedByAlias = "du";

    /// <summary>How many live topics the department owns.</summary>
    private static readonly string TopicCountColumn =
        $"""
        (SELECT count(*)::int FROM {Support}."TicketTopics" {TopicAlias}
         WHERE {TopicAlias}."DepartmentId" = {DapperFluentQueryBuilder<TicketDepartmentEntity>.RootColumn(nameof(TicketDepartmentEntity.Id))}
           AND {TopicAlias}."IsDeleted" = FALSE)
        """;

    /// <summary>How many live, still-open tickets the department owns.</summary>
    private static readonly string OpenTicketCountColumn =
        $"""
        (SELECT count(*)::int FROM {Support}."Tickets" t
         WHERE t."DepartmentId" = {DapperFluentQueryBuilder<TicketDepartmentEntity>.RootColumn(nameof(TicketDepartmentEntity.Id))}
           AND t."IsDeleted" = FALSE
           AND t."Status" <> {(int)TicketStatus.Closed})
        """;

    /// <inheritdoc />
    public Task<IReadOnlyList<TicketDepartmentListItemDto>> GetAllAsync(CancellationToken ct = default) =>
        DapperFluentQueryBuilder<TicketDepartmentEntity>.Create($"{Support}.TicketDepartments", x => x.Id)
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.Name)
            .Select(x => x.Description)
            .Select(x => x.IsActive)
            .Select(x => x.DisplayOrder)
            .SelectExpression(TopicCountColumn, nameof(TicketDepartmentListItemDto.TopicCount))
            .SelectExpression(OpenTicketCountColumn, nameof(TicketDepartmentListItemDto.OpenTicketCount))
            .Select(x => x.CreatedAt)
            .Select(x => x.UpdatedAt)
            .OrderBy(x => x.DisplayOrder)
            .TieBreakBy(x => x.Id)
            .GetAllAsync<TicketDepartmentListItemDto>(dataSource, ct);

    /// <inheritdoc />
    public Task<TicketDepartmentDto?> GetByIdAsync(TicketDepartmentId id, CancellationToken ct = default) =>
        DapperFluentQueryBuilder<TicketDepartmentEntity>.Create($"{Support}.TicketDepartments", x => x.Id)
            .Where(x => x.Id, id.Value)
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.Name)
            .Select(x => x.Description)
            .Select(x => x.IsActive)
            .Select(x => x.DisplayOrder)
            .Limit(1)
            .GetFirstOrDefaultAsync<TicketDepartmentDto>(dataSource, ct);

    /// <inheritdoc />
    public Task<IReadOnlyList<TicketDepartmentTrashItemDto>> GetDeletedAsync(CancellationToken ct = default) =>
        DapperFluentQueryBuilder<TicketDepartmentEntity>.Create($"{Support}.TicketDepartments", x => x.Id)
            .LeftJoin<UserEntity>($"{Identity}.Users", x => x.DeletedBy, u => u.Id, DeletedByAlias)
            .Builder
            .Where(x => x.IsDeleted, true)
            .IgnoreQueryFilters()
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.Name)
            .Select(x => x.Description)
            .Select(x => x.DisplayOrder)
            .Select(x => x.CreatedAt)
            .Select(x => x.DeletedAt)
            .SelectExpression(
                $"""CASE WHEN {DeletedByAlias}."Id" IS NULL THEN NULL ELSE trim({DeletedByAlias}."FirstName" || ' ' || {DeletedByAlias}."LastName") END""",
                nameof(TicketDepartmentTrashItemDto.DeletedByName))
            .OrderBy(x => x.DeletedAt, true)
            .TieBreakBy(x => x.Id)
            .GetAllAsync<TicketDepartmentTrashItemDto>(dataSource, ct);

    /// <inheritdoc />
    public async Task<IReadOnlyList<TicketDepartmentWithTopicsOptionDto>> GetActiveWithTopicsAsync(
        CancellationToken ct = default)
    {
        var rows = await DapperFluentQueryBuilder<TicketDepartmentEntity>.Create($"{Support}.TicketDepartments", x => x.Id)
            .Join<TicketTopicEntity>($"{Support}.TicketTopics", d => d.Id, tp => tp.DepartmentId, TopicAlias)
            .Builder
            .Where(x => x.IsDeleted, false)
            .Where(x => x.IsActive, true)
            .WhereFrom<TicketTopicEntity>(tp => tp.IsDeleted, false)
            .WhereFrom<TicketTopicEntity>(tp => tp.IsActive, true)
            .ClearSelect()
            .Select(x => x.Id, nameof(ActiveDepartmentTopicRow.DepartmentId))
            .Select(x => x.Name, nameof(ActiveDepartmentTopicRow.DepartmentName))
            .Select(x => x.Description, nameof(ActiveDepartmentTopicRow.DepartmentDescription))
            .SelectFrom<TicketTopicEntity>(tp => tp.Id, nameof(ActiveDepartmentTopicRow.TopicId))
            .SelectFrom<TicketTopicEntity>(tp => tp.Title, nameof(ActiveDepartmentTopicRow.TopicTitle))
            .SelectFrom<TicketTopicEntity>(tp => tp.Priority, nameof(ActiveDepartmentTopicRow.TopicPriority))
            .SelectFrom<TicketTopicEntity>(tp => tp.DisplayOrder, nameof(ActiveDepartmentTopicRow.TopicDisplayOrder))
            .OrderBy(x => x.DisplayOrder)
            .TieBreakBy(x => x.Id)
            .GetAllAsync<ActiveDepartmentTopicRow>(dataSource, ct);

        var result = new List<TicketDepartmentWithTopicsOptionDto>();
        var grouped = rows.GroupBy(x => (x.DepartmentId, x.DepartmentName, x.DepartmentDescription));

        foreach (var group in grouped)
        {
            // The department owns the order of the departments; the topic row owns the order inside it.
            var topics = group
                .OrderBy(x => x.TopicDisplayOrder)
                .ThenBy(x => x.TopicId)
                .Select(x => new TicketTopicOptionDto(x.TopicId, x.TopicTitle, x.TopicPriority))
                .ToList();

            result.Add(new TicketDepartmentWithTopicsOptionDto(
                group.Key.DepartmentId,
                group.Key.DepartmentName,
                group.Key.DepartmentDescription,
                topics));
        }

        return result;
    }

    private sealed record ActiveDepartmentTopicRow(
        long DepartmentId,
        string DepartmentName,
        string? DepartmentDescription,
        long TopicId,
        string TopicTitle,
        int TopicPriority,
        int TopicDisplayOrder);
}
