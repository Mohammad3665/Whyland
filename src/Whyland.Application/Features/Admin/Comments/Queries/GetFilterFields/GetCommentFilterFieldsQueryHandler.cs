using Whyland.Application.Common.Helpers;
using Whyland.Domain.Model.Interactions.Comment.Entities;
using Whyland.Shared.Filters;

namespace Whyland.Application.Features.Admin.Comments.Queries.GetFilterFields;

/// <summary>Handles <see cref="GetCommentFilterFieldsQuery"/> by reading comment properties and adding computed/joined fields.</summary>
public sealed class GetCommentFilterFieldsQueryHandler :
    IQueryHandler<GetCommentFilterFieldsQuery, IReadOnlyList<FilterFieldDto>>
{
    private static readonly Dictionary<string, string> Labels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Id"] = "شناسه",
        ["Body"] = "متن دیدگاه",
        ["AuthorId"] = "شناسه نویسنده",
        ["AuthorName"] = "نام نویسنده",
        ["TargetType"] = "نوع",
        ["CourseId"] = "شناسه دوره",
        ["CourseName"] = "نام دوره",
        ["BlogPostId"] = "شناسه مقاله",
        ["BlogPostTitle"] = "عنوان مقاله",
        ["ParentId"] = "شناسه دیدگاه والد",
        ["CreatedAt"] = "تاریخ ایجاد",
        ["CreatedBy"] = "ایجاد شده توسط",
        ["CreatedByName"] = "نام ایجادکننده",
        ["UpdatedAt"] = "تاریخ آخرین ویرایش",
        ["UpdatedBy"] = "ویرایش شده توسط",
        ["UpdatedByName"] = "نام ویرایش‌کننده",
        ["DeletedAt"] = "تاریخ حذف",
        ["DeletedBy"] = "حذف شده توسط",
        ["DeletedByName"] = "نام حذف‌کننده",
        ["IsDeleted"] = "حذف‌شده",
    };

    private static readonly FilterFieldDto[] Computed =
    [
        new("AuthorName", Labels["AuthorName"], "string", FilterFieldCatalog.Text),
        new("DeletedByName", Labels["DeletedByName"], "string", FilterFieldCatalog.Text),
    ];

    private static readonly HashSet<string> ExcludedFields =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "Id", "ParentId", "IsDeleted", "DeletedBy", "CreatedBy", "UpdatedBy",
            "CourseId", "BlogPostId", "AuthorId"
        };

    /// <summary>Returns the filterable fields for scoped comment moderation tables.</summary>
    /// <param name="query">Empty filter-fields query.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result holding the iread only list, or the reason the operation failed.</returns>
    public Task<Result<IReadOnlyList<FilterFieldDto>>> Handle(
        GetCommentFilterFieldsQuery query, CancellationToken ct)
    {
        var fields = FilterFieldCatalog
            .Describe(typeof(Comment), Labels, ExcludedFields)
            .ToList();

        var insertIndex = Math.Min(1, fields.Count);
        fields.InsertRange(insertIndex, Computed);

        return Task.FromResult(Result<IReadOnlyList<FilterFieldDto>>.Success(fields));
    }
}
