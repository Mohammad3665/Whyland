namespace Whyland.Application.Features.Admin.BlogCategories.Queries.GetFilterFields;

/// <summary>Handles <see cref="GetBlogCategoryFilterFieldsQuery"/> by reading the blog category properties and the columns the listing computes.</summary>
public sealed class GetBlogCategoryFilterFieldsQueryHandler :
    IQueryHandler<GetBlogCategoryFilterFieldsQuery, IReadOnlyList<FilterFieldDto>>
{
    #region Fields
    private static readonly string[] Equality =
    [
        nameof(FilterOperator.Equals), nameof(FilterOperator.NotEquals)
    ];

    private static readonly string[] Text =
    [
        .. Equality,
        nameof(FilterOperator.Contains), nameof(FilterOperator.StartsWith), nameof(FilterOperator.EndsWith)
    ];

    private static readonly string[] Range =
    [
        .. Equality,
        nameof(FilterOperator.GreaterThan), nameof(FilterOperator.GreaterThanOrEqual),
        nameof(FilterOperator.LessThan), nameof(FilterOperator.LessThanOrEqual)
    ];
    #endregion

    #region Helpers
    private static readonly string[] List = [.. Equality, nameof(FilterOperator.In)];

    /// <summary>Persian labels for the blog category fields. Anything not listed keeps its property name, so a missing label costs a label, never a filter.</summary>
    private static readonly Dictionary<string, string> Labels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Id"] = "شناسه",
        ["Name"] = "نام",
        ["LatinName"] = "نام لاتین",
        ["Slug"] = "اسلاگ",
        ["DisplayOrder"] = "ترتیب نمایش",
        ["ParentId"] = "شناسه والد",
        ["ParentName"] = "نام والد",
        ["Depth"] = "سطح درخت",
        ["PostCount"] = "تعداد مقاله‌ها",
        ["IsActive"] = "وضعیت",
        ["CreatedAt"] = "تاریخ ایجاد",
        ["CreatedBy"] = "ایجاد شده توسط",
        ["UpdatedAt"] = "تاریخ آخرین ویرایش",
        ["UpdatedBy"] = "ویرایش شده توسط",
        ["DeletedAt"] = "تاریخ حذف",
        ["DeletedBy"] = "حذف شده توسط",
        ["IsDeleted"] = "حذف‌شده",
    };

    /// <summary>The columns the listing computes from the tree walk and the post table instead of reading them from the category itself, so reflection over the entity cannot see them.</summary>
    /// <summary>The soft-delete columns are never offered by the live listing: a deleted row does not reach it, and a live one has all three empty.</summary>
    private static readonly HashSet<string> SoftDeleteFields =
        new(StringComparer.OrdinalIgnoreCase) { "Id", "ParentId", "IsDeleted", "DeletedAt", "DeletedBy" };

    private static readonly FilterFieldDto[] Computed =
    [
        new("ParentName", Labels["ParentName"], "string", Text),

        // The blog taxonomy is uncapped: the entity owns the lower end of the range and
        // there is no upper one, so the picker leaves Max null instead of refusing a deep level.
        new("Depth", Labels["Depth"], "number", Range, null, BlogCategory.MinDepth),

        new("PostCount", Labels["PostCount"], "number", Range, null, 0),
    ];

    /// <summary>Returns the filterable fields of a blog category: the entity's own scalar properties in declaration order, then the computed columns.</summary>
    /// <param name="query">The query (carries no parameters).</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result holding the iread only list, or the reason the operation failed.</returns>
    public Task<Result<IReadOnlyList<FilterFieldDto>>> Handle(
        GetBlogCategoryFilterFieldsQuery query, CancellationToken ct)
    {
        var fields = typeof(BlogCategory)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(x => x.CanRead && !SoftDeleteFields.Contains(x.Name))
            .Select(Describe)
            .Where(x => x is not null)
            .Select(x => x!)
            .ToList();

        fields.AddRange(Computed);

        return Task.FromResult(Result<IReadOnlyList<FilterFieldDto>>.Success(fields));
    }

    /// <summary>Maps one property to its picker entry, or null when it cannot be filtered by a single value (navigations and collections such as the children or the posts).</summary>
    /// <param name="property">The blog category property.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    private static FilterFieldDto? Describe(PropertyInfo property)
    {
        var label = Labels.TryGetValue(property.Name, out var text) ? text : property.Name;

        // The picker offers the type the column stores, so an identifier is opened into the key it
        // wraps; left wrapped it would look like an unknown struct and the field would vanish from
        // the picker even though the query repository whitelists it.
        var type = StronglyTypedIds.Unwrap(property.PropertyType);

        if (type == typeof(string))
            return new FilterFieldDto(property.Name, label, "string", Text);

        if (type == typeof(bool))
            return new FilterFieldDto(property.Name, label, "bool", Equality, ["true", "false"]);

        if (type == typeof(Guid))
            // The audit columns name an account, so they are filtered by picking one of the
            // existing users; any other guid stays a typed value.
            return property.Name.EndsWith("By", StringComparison.Ordinal)
                ? new FilterFieldDto(property.Name, label, "user", List)
                : new FilterFieldDto(property.Name, label, "guid", List);

        if (type == typeof(DateTime) || type == typeof(DateTimeOffset) || type == typeof(DateOnly))
            return new FilterFieldDto(property.Name, label, "date", Range);

        if (type.IsEnum)
            return new FilterFieldDto(property.Name, label, "enum", List, [.. Enum.GetNames(type)]);

        if (NumericTypes.Contains(type))
            return new FilterFieldDto(property.Name, label, "number", Range);

        // Anything left is a navigation or a collection, which no single value can filter.
        return null;
    }
    #endregion

    /// <summary>Number types matched explicitly, so collection types are never offered.</summary>
    private static readonly HashSet<Type> NumericTypes =
    [
        typeof(byte), typeof(short), typeof(int), typeof(long),
        typeof(sbyte), typeof(ushort), typeof(uint), typeof(ulong),
        typeof(float), typeof(double), typeof(decimal),
    ];
}
