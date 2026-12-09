using Whyland.Infrastructure.Persistence.Queries;
using Whyland.Shared.Dtos.Support;
using TicketDepartmentEntity = Whyland.Domain.Model.Support.TicketDepartment.Entities.TicketDepartment;
using TicketEntity = Whyland.Domain.Model.Support.Ticket.Entities.Ticket;
using TicketTopicEntity = Whyland.Domain.Model.Support.TicketTopic.Entities.TicketTopic;
using UserEntity = Whyland.Domain.Model.Identity.User.Entities.User;

namespace Whyland.Infrastructure.Persistence.Repositories.Support.TicketTopic;

/// <summary>Dapper-backed read repository for support topics belonging to departments.</summary>
public sealed class TicketTopicQueryRepository(NpgsqlDataSource dataSource) : ITicketTopicQueryRepository
{
    private const string Support = SchemaConstants.Support;
    private const string Identity = SchemaConstants.Identity;
    private const string DepartmentAlias = "d";
    private const string DeletedByAlias = "du";

    /// <summary>How many live, still-open tickets the topic classifies.</summary>
    private static readonly string OpenTicketCountColumn =
        $"""
        (SELECT count(*)::int FROM {Support}."Tickets" t
         WHERE t."TopicId" = {DapperFluentQueryBuilder<TicketTopicEntity>.RootColumn(nameof(TicketTopicEntity.Id))}
           AND t."IsDeleted" = FALSE
           AND t."Status" <> {(int)TicketStatus.Closed})
        """;

    /// <inheritdoc />
    public Task<IReadOnlyList<TicketTopicListItemDto>> GetByDepartmentAsync(
        TicketDepartmentId departmentId,
        CancellationToken ct = default) =>
        DapperFluentQueryBuilder<TicketTopicEntity>.Create($"{Support}.TicketTopics", x => x.Id)
            .Where(x => x.DepartmentId, departmentId.Value)
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.DepartmentId)
            .Select(x => x.Title)
            .Select(x => x.Priority)
            .Select(x => x.IsActive)
            .Select(x => x.DisplayOrder)
            .SelectExpression(OpenTicketCountColumn, nameof(TicketTopicListItemDto.OpenTicketCount))
            .Select(x => x.CreatedAt)
            .Select(x => x.UpdatedAt)
            .OrderBy(x => x.DisplayOrder)
            .TieBreakBy(x => x.Id)
            .GetAllAsync<TicketTopicListItemDto>(dataSource, ct);

    /// <inheritdoc />
    public Task<IReadOnlyList<TicketTopicTrashItemDto>> GetDeletedAsync(
        TicketDepartmentId? departmentId = null,
        CancellationToken ct = default) =>
        DapperFluentQueryBuilder<TicketTopicEntity>.Create($"{Support}.TicketTopics", x => x.Id)
            .Join<TicketDepartmentEntity>($"{Support}.TicketDepartments", x => x.DepartmentId, d => d.Id, DepartmentAlias)
            .Builder
            .LeftJoin<UserEntity>($"{Identity}.Users", x => x.DeletedBy, u => u.Id, DeletedByAlias)
            .Builder
            .Where(x => x.IsDeleted, true)
            .WhereIf(departmentId is not null, x => x.DepartmentId, departmentId is { } scope ? scope.Value : null)
            .IgnoreQueryFilters()
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.DepartmentId)
            .SelectFrom<TicketDepartmentEntity>(d => d.Name, nameof(TicketTopicTrashItemDto.DepartmentName))
            .Select(x => x.Title)
            .Select(x => x.Priority)
            .Select(x => x.DisplayOrder)
            .Select(x => x.CreatedAt)
            .Select(x => x.DeletedAt)
            .SelectExpression(
                $"""CASE WHEN {DeletedByAlias}."Id" IS NULL THEN NULL ELSE trim({DeletedByAlias}."FirstName" || ' ' || {DeletedByAlias}."LastName") END""",
                nameof(TicketTopicTrashItemDto.DeletedByName))
            .OrderBy(x => x.DeletedAt, true)
            .TieBreakBy(x => x.Id)
            .GetAllAsync<TicketTopicTrashItemDto>(dataSource, ct);
}
