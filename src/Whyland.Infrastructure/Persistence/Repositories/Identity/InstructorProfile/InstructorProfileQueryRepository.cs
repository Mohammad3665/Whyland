using UserEntity = Whyland.Domain.Model.Identity.User.Entities.User;
using UserProfileEntity = Whyland.Domain.Model.Identity.UserProfile.Entities.UserProfile;
using InstructorProfileEntity = Whyland.Domain.Model.Identity.InstructorProfile.Entities.InstructorProfile;
using Whyland.Infrastructure.Persistence.Queries;
using Whyland.Shared.Dtos.Identity.InstructorProfile;
using System.Linq.Expressions;

namespace Whyland.Infrastructure.Persistence.Repositories.Identity.InstructorProfile;

/// <summary>
/// Dapper read side of instructor profiles. The table runs on the shared data-table engine;
/// details and the eligible-account list are small direct reads.
/// </summary>
public sealed class InstructorProfileQueryRepository(NpgsqlDataSource dataSource)
    : IInstructorProfileQueryRepository
{
    private const string IdentitySchema = SchemaConstants.Identity;

    /// <summary>Public prefix every stored image path is served under.</summary>
    private const string UploadsRoot = "/uploads/images/";

    /// <summary>
    /// The ordinary account avatar, resolved to a public URL. A value that already is an absolute
    /// URL - the picture a provider published for the account - is passed through unchanged,
    /// because prefixing the upload root would never resolve.
    /// </summary>
    private const string ProfileAvatarExpression = """
        CASE WHEN NULLIF(TRIM(p."Avatar"), '') IS NULL THEN NULL
             WHEN TRIM(p."Avatar") LIKE '/%' OR TRIM(p."Avatar") LIKE 'http://%' OR TRIM(p."Avatar") LIKE 'https://%' THEN TRIM(p."Avatar")
             ELSE '/uploads/images/' || TRIM(p."Avatar") END
        """;

    /// <summary>
    /// The image the list shows for an instructor: the picture of the instructor profile when it has
    /// one, otherwise the avatar of the owning account, which is where a teacher's own upload lives.
    /// </summary>
    private static readonly string ProfileImageExpression = $$"""
        COALESCE(
            CASE WHEN NULLIF(TRIM(ip."ProfileImage"), '') IS NULL THEN NULL
                 WHEN TRIM(ip."ProfileImage") LIKE '/%' OR TRIM(ip."ProfileImage") LIKE 'http://%' OR TRIM(ip."ProfileImage") LIKE 'https://%' THEN TRIM(ip."ProfileImage")
                 ELSE '{{UploadsRoot}}' || TRIM(ip."ProfileImage") END,
            {{ProfileAvatarExpression}})
        """;

    private const string CourseCountExpression = """
        COALESCE((
            SELECT COUNT(*)::int
            FROM catalog."CourseInstructors" ci
            JOIN catalog."Courses" c ON c."Id" = ci."CourseId" AND c."IsDeleted" = FALSE
            WHERE ci."InstructorProfileId" = ip."Id"
        ), 0)
        """;

    private const string From = $"""
        {IdentitySchema}."InstructorProfiles" ip
        JOIN {IdentitySchema}."Users" u ON u."Id" = ip."UserId"
        LEFT JOIN {IdentitySchema}."UserProfiles" p ON p."UserId" = u."Id"
        """;

    private static readonly SqlDataTableSpec TableSpec = new(
        from: From,
        baseWhere: "TRUE",
        defaultOrder: """ip."CreatedAt" DESC, ip."Id" DESC""",
        columns: SqlDataTableSpec.WithExtras(
            SqlDataTableSpec.ColumnsOf<Domain.Model.Identity.InstructorProfile.Entities.InstructorProfile>(
                "ip", ["ProfileImage"]),
            [
                ("FirstName", "u.\"FirstName\"", typeof(string)),
                ("LastName", "u.\"LastName\"", typeof(string)),
                ("Email", "u.\"Email\"", typeof(string)),
                ("PhoneNumber", "u.\"PhoneNumber\"", typeof(string)),
                ("ProfileImageUrl", ProfileImageExpression, typeof(string)),
                ("CourseCount", CourseCountExpression, typeof(int)),
            ]),
        searchColumns:
        [
            "FirstName",
            "LastName",
            "Email",
            "PhoneNumber",
            "Specialization",
        ]);

    public Task<DataTableResult<InstructorProfileListItemDto>> GetForDataTableAsync(
        DataTableFilter filter,
        IReadOnlyList<FilterCondition>? conditions = null,
        CancellationToken ct = default)
        => TableSpec.GetDataTableAsync<InstructorProfileListItemDto>(dataSource, filter, conditions, ct);

    private async Task<InstructorProfileDetailsDto?> GetDetailsAsync(
        Expression<Func<InstructorProfileEntity, object?>> predicate,
        object value,
        CancellationToken ct)
    {
        // The picture of the profile, otherwise the avatar of the owning account: a teacher who
        // uploaded a face on the account page must not end up with initials on this page.
        const string profileImageExpr = """
            COALESCE(
                CASE WHEN NULLIF({0}, '') IS NULL THEN NULL
                     WHEN {0} LIKE '/%' OR {0} LIKE 'http://%' OR {0} LIKE 'https://%' THEN {0}
                     ELSE '/uploads/images/' || {0} END,
                CASE WHEN NULLIF({1}, '') IS NULL THEN NULL
                     WHEN {1} LIKE '/%' OR {1} LIKE 'http://%' OR {1} LIKE 'https://%' THEN {1}
                     ELSE '/uploads/images/' || {1} END)
            """;

        const string courseCountExpr = """
            COALESCE((
                SELECT COUNT(*)::int
                FROM catalog."CourseInstructors" ci
                JOIN catalog."Courses" c ON c."Id" = ci."CourseId" AND c."IsDeleted" = FALSE
                WHERE ci."InstructorProfileId" = {0}
            ), 0)
            """;

        var profileImage = string.Format(
            profileImageExpr,
            DapperFluentQueryBuilder<InstructorProfileEntity>.RootColumn("ProfileImage"),
            "\"p\".\"Avatar\"");
        var courseCount = string.Format(courseCountExpr, DapperFluentQueryBuilder<InstructorProfileEntity>.RootColumn("Id"));

        // The two joins are named because the image expression reads both aliases; a join returns a
        // reference to the joined table, so they are added first and the select chain starts after.
        var builder = DapperFluentQueryBuilder<InstructorProfileEntity>
            .Create("identity.InstructorProfiles")
            .ClearSelect();

        builder.Join<InstructorProfileEntity, UserEntity>("identity.Users", x => x.UserId, u => u.Id, "u");
        builder.LeftJoin<InstructorProfileEntity, UserProfileEntity>(
            "identity.UserProfiles", x => x.UserId, p => p.UserId, "p");

        builder = builder
            .SelectFrom<InstructorProfileEntity>(x => x.Id)
            .SelectFrom<InstructorProfileEntity>(x => x.UserId)
            .SelectFrom<UserEntity>(x => x.FirstName, "FirstName")
            .SelectFrom<UserEntity>(x => x.LastName, "LastName")
            .SelectFrom<UserEntity>(x => x.Email, "Email")
            .SelectFrom<UserEntity>(x => x.PhoneNumber, "PhoneNumber")
            .SelectExpression(profileImage, "ProfileImageUrl")
            .SelectFrom<InstructorProfileEntity>(x => x.Bio)
            .SelectFrom<InstructorProfileEntity>(x => x.Biography)
            .SelectFrom<InstructorProfileEntity>(x => x.Specialization)
            .SelectFrom<InstructorProfileEntity>(x => x.Website)
            .SelectFrom<InstructorProfileEntity>(x => x.LinkedIn)
            .SelectFrom<InstructorProfileEntity>(x => x.Instagram)
            .SelectFrom<InstructorProfileEntity>(x => x.ShebaNumber)
            .SelectFrom<InstructorProfileEntity>(x => x.BankAccountNumber)
            .SelectExpression(courseCount, "CourseCount")
            .SelectFrom<InstructorProfileEntity>(x => x.CreatedAt)
            .SelectFrom<InstructorProfileEntity>(x => x.UpdatedAt)
            .Where(predicate, value)
            .Limit(1);

        var query = builder.Build();

        await using var connection = await dataSource.OpenConnectionAsync(ct);
        return await connection.QueryFirstOrDefaultAsync<InstructorProfileDetailsDto>(
            new CommandDefinition(query.Sql, query.Parameters, cancellationToken: ct));
    }

    public Task<InstructorProfileDetailsDto?> GetByIdAsync(InstructorProfileId id, CancellationToken ct = default)
        => GetDetailsAsync(x => x.Id, id.Value, ct);

    public Task<InstructorProfileDetailsDto?> GetByUserIdAsync(UserId userId, CancellationToken ct = default)
        => GetDetailsAsync(x => x.UserId, userId.Value, ct);

    public async Task<IReadOnlyList<InstructorUserOptionDto>> GetEligibleUsersAsync(
        CancellationToken ct = default)
    {
        const string sql = $"""
            SELECT u."Id",
                   u."FirstName" || ' ' || u."LastName" AS "Name",
                   u."Email",
                   u."PhoneNumber"
            FROM {IdentitySchema}."Users" u
            WHERE u."IsActive" = TRUE
              AND NOT EXISTS (
                  SELECT 1 FROM {IdentitySchema}."InstructorProfiles" ip
                  WHERE ip."UserId" = u."Id")
            ORDER BY u."FirstName", u."LastName";
            """;

        await using var connection = await dataSource.OpenConnectionAsync(ct);
        var users = await connection.QueryAsync<InstructorUserOptionDto>(
            new CommandDefinition(sql, cancellationToken: ct));

        return users.AsList();
    }
}