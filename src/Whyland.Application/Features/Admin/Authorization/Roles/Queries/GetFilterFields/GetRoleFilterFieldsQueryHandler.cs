using Whyland.Application.Common.Helpers;
using Whyland.Shared.Dtos.Authorization.Role;

namespace Whyland.Application.Features.Admin.Authorization.Roles.Queries.GetFilterFields;

/// <summary>Handles <see cref="GetRoleFilterFieldsQuery"/> by reading the role properties through the shared <see cref="FilterFieldCatalog"/>.</summary>
public sealed class GetRoleFilterFieldsQueryHandler :
    IQueryHandler<GetRoleFilterFieldsQuery, IReadOnlyList<FilterFieldDto>>
{
    /// <summary>Persian labels for the role fields. Anything not listed keeps its property name, so a missing label costs a label, never a filter.</summary>
    private static readonly Dictionary<string, string> Labels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Id"] = "شناسه",
        ["Name"] = "نام نقش",
        ["Title"] = "عنوان نقش",
        ["IsSystem"] = "نقش سیستمی",
        ["UserCount"] = "تعداد کاربران",
        ["PermissionCount"] = "تعداد دسترسی‌ها",
        ["CreatedAt"] = "تاریخ ایجاد",
        ["CreatedBy"] = "ایجاد شده توسط",
        ["UpdatedAt"] = "تاریخ آخرین ویرایش",
        ["UpdatedBy"] = "ویرایش شده توسط",
    };

    /// <summary>Soft-delete bookkeeping is not offered: deleted roles never appear in this listing, so a condition on those columns could only ever return nothing.</summary>
    private static readonly string[] Hidden =
    [
        nameof(Role.Id),
        nameof(Role.IsDeleted),
        nameof(Role.DeletedAt),
        nameof(Role.DeletedBy),
    ];

    /// <summary>Returns the filterable fields of a role: the entity's own columns in declaration order, then the two counts.</summary>
    /// <param name="query">The query (carries no parameters).</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result holding the iread only list, or the reason the operation failed.</returns>
    public Task<Result<IReadOnlyList<FilterFieldDto>>> Handle(
        GetRoleFilterFieldsQuery query, CancellationToken ct)
    {
        var fields = FilterFieldCatalog.Describe(typeof(Role), Labels, Hidden).ToList();

        fields.Add(new FilterFieldDto(nameof(RoleListItemDto.UserCount), Labels["UserCount"], "number", FilterFieldCatalog.Range));
        fields.Add(new FilterFieldDto(nameof(RoleListItemDto.PermissionCount), Labels["PermissionCount"], "number", FilterFieldCatalog.Range));

        return Task.FromResult(Result<IReadOnlyList<FilterFieldDto>>.Success(fields));
    }
}
