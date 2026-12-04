using Whyland.Infrastructure.Persistence.Queries;
using Whyland.Shared.Dtos.Content.Faq;
using FaqEntity = Whyland.Domain.Model.Content.Faq.Entities.Faq;
using UserEntity = Whyland.Domain.Model.Identity.User.Entities.User;

namespace Whyland.Infrastructure.Persistence.Repositories.Content.Faq;

/// <summary>Represents a Dapper-based query repository for the <c>Faq</c> aggregate.</summary>
/// <param name="dataSource">
/// The <see cref="NpgsqlDataSource"/> used to open pooled connections to the PostgreSQL database.
/// </param>
public class FaqQueryRepository(NpgsqlDataSource dataSource) : IFaqQueryRepository
{
    const string content = SchemaConstants.Content;

    /// <summary>The admin list of FAQs.</summary>
    private static readonly SqlDataTableSpec TableSpec = new(
        from: $"""
            {content}."Faqs" f
            """,
        baseWhere: """f."IsDeleted" = FALSE""",
        defaultOrder: """f."DisplayOrder" ASC, f."Id" ASC""",
        columns: SqlDataTableSpec.ColumnsOf<FaqEntity>("f"),
        searchColumns: ["Title", "Description"]);

    /// <inheritdoc/>
    public Task<IReadOnlyList<FaqPublicItemDto>> GetActiveListAsync(CancellationToken ct = default)
        => DapperFluentQueryBuilder<FaqEntity>.Create(
                $"{content}.Faqs", x => x.Title, x => x.Description)
            .Where(x => x.IsActive, true)
            .Sortable(x => x.DisplayOrder)
            .OrderBy(nameof(FaqEntity.DisplayOrder))
            .TieBreakBy(x => x.Id)
            .GetAllAsync<FaqPublicItemDto>(dataSource, ct);

    /// <inheritdoc/>
    public Task<FaqDto?> GetByIdAsync(FaqId id, CancellationToken ct = default)
        => DapperFluentQueryBuilder<FaqEntity>.Create(
                $"{content}.Faqs", x => x.Id, x => x.Title, x => x.Description,
                x => x.DisplayOrder, x => x.IsActive, x => x.CreatedAt, x => x.UpdatedAt)
            .Where(x => x.Id, id.Value)
            .GetFirstOrDefaultAsync<FaqDto>(dataSource, ct);

    /// <inheritdoc/>
    public Task<DataTableResult<FaqListItemDto>> GetForDataTableAsync(
        DataTableFilter filter,
        CancellationToken ct = default)
        => TableSpec.GetDataTableAsync<FaqListItemDto>(dataSource, filter, null, ct);

    /// <summary>Returns the soft-deleted FAQs, newest deletion first.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The soft-deleted FAQ items.</returns>
    public Task<IReadOnlyList<FaqTrashItemDto>> GetDeletedAsync(CancellationToken ct = default)
        => DapperFluentQueryBuilder<FaqEntity>.Create(
                $"{content}.Faqs",
                x => x.Id,
                x => x.Title,
                x => x.Description,
                x => x.DisplayOrder,
                x => x.IsActive,
                x => x.CreatedAt,
                x => x.DeletedAt)
            .LeftJoin<UserEntity>($"{SchemaConstants.Identity}.Users", x => x.DeletedBy, u => u.Id, "du")
            .Builder
            .SelectExpression("du.\"FirstName\" || ' ' || du.\"LastName\"", nameof(FaqTrashItemDto.DeletedByName))
            .Where(x => x.IsDeleted, true)
            .IgnoreQueryFilters()
            .OrderBy(x => x.DeletedAt, true)
            .GetAllAsync<FaqTrashItemDto>(dataSource, ct);
}
