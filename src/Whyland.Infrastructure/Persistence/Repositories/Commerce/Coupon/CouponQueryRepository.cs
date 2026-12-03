using Whyland.Domain.Model.Commerce.Coupon.Repositories;
using Whyland.Infrastructure.Persistence.Extensions;
using Whyland.Infrastructure.Persistence.Queries;
using Whyland.Shared.Dtos.Commerce.Admin.Coupons;
using Whyland.Shared.Filters;

using CouponEntity = Whyland.Domain.Model.Commerce.Coupon.Entities.Coupon;
using UserEntity = Whyland.Domain.Model.Identity.User.Entities.User;

namespace Whyland.Infrastructure.Persistence.Repositories.Commerce.Coupon;

/// <summary>
/// Dapper-backed read side of the coupon administration page (s9.4.14).
/// </summary>
/// <param name="dataSource">The <see cref="NpgsqlDataSource"/> used to open pooled connections.</param>
public sealed class CouponQueryRepository(NpgsqlDataSource dataSource) : ICouponQueryRepository
{
    private const string commerce = SchemaConstants.Commerce;
    private const string identity = SchemaConstants.Identity;

    /// <summary>
    /// The state the list filters on, computed here rather than in the browser: the checkout decides
    /// applicability with the database clock, so a badge derived from a client date could claim a coupon
    /// works while the checkout refuses it.
    /// </summary>
    private const string StatusColumn = """
        CASE
            WHEN c."IsActive" = FALSE THEN 'Inactive'
            WHEN c."StartDate" > now() THEN 'Scheduled'
            WHEN c."EndDate" < now() THEN 'Expired'
            WHEN c."UsageLimit" IS NOT NULL AND c."UsedCount" >= c."UsageLimit" THEN 'Exhausted'
            ELSE 'Active'
        END
        """;

    /// <summary>
    /// The coupon table with the derived state. The deletion columns stay out of the whitelist: a
    /// whitelisted column is reachable by name from a request, and a live-row filter is this query's own
    /// business, not the operator's.
    /// </summary>
    private static readonly SqlDataTableSpec TableSpec = new(
        from: $"""
            {commerce}."Coupons" c
            """,
        baseWhere: """c."IsDeleted" = FALSE""",
        defaultOrder: """c."CreatedAt" DESC, c."Id" DESC""",
        columns: SqlDataTableSpec.WithExtras(
            SqlDataTableSpec.ColumnsOf<CouponEntity>("c", ["IsDeleted", "DeletedAt", "DeletedBy"]),
            [("Status", StatusColumn, typeof(string))]),
        searchColumns: [nameof(CouponEntity.Code), "Status"]);

    /// <inheritdoc />
    public Task<DataTableResult<CouponListItemDto>> GetForDataTableAsync(
        DataTableFilter filter,
        IReadOnlyList<FilterCondition>? conditions = null,
        CancellationToken ct = default)
        => TableSpec.GetDataTableAsync<CouponListItemDto>(dataSource, filter, conditions, ct);

    /// <inheritdoc />
    public Task<IReadOnlyList<CouponTrashItemDto>> GetDeletedAsync(CancellationToken ct = default)
    {
        var idColumn = DapperFluentQueryBuilder<CouponEntity>.RootColumn(nameof(CouponEntity.Id));

        return DapperFluentQueryBuilder<CouponEntity>.Create(
                $"{commerce}.Coupons",
                x => x.Id,
                x => x.Code,
                x => x.Type,
                x => x.Value,
                x => x.MinOrderAmount,
                x => x.UsageLimit,
                x => x.UsedCount,
                x => x.StartDate,
                x => x.EndDate,
                x => x.IsActive,
                x => x.CreatedAt,
                x => x.DeletedAt)
            .SelectExpression(
                $"(SELECT COUNT(*) FROM {commerce}.\"Orders\" o WHERE o.\"CouponId\" = {idColumn})",
                nameof(CouponTrashItemDto.OrderCount))
            .LeftJoin<UserEntity>($"{identity}.Users", x => x.CreatedBy, u => u.Id, "cu")
            .Builder
            .SelectExpression("cu.\"FirstName\" || ' ' || cu.\"LastName\"", nameof(CouponTrashItemDto.CreatedByName))
            .LeftJoin<UserEntity>($"{identity}.Users", x => x.DeletedBy, u => u.Id, "du")
            .Builder
            .SelectExpression("du.\"FirstName\" || ' ' || du.\"LastName\"", nameof(CouponTrashItemDto.DeletedByName))
            .Where(x => x.IsDeleted, true)
            .IgnoreQueryFilters()
            .OrderBy(x => x.DeletedAt, true)
            .GetAllAsync<CouponTrashItemDto>(dataSource, ct);
    }
}
