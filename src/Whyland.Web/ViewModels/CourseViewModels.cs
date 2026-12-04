using System.Globalization;
using System.Text;

using Whyland.Shared.Dtos.Catalog.PublicCourse;
using Whyland.Shared.Dtos.Interactions.Comment;
using Whyland.Shared.Filters;

namespace Whyland.Web.ViewModels;

/// <summary>Composes the query string of the public listing from one state, so the sidebar, the sort box, the pager and the controller's redirects all produce the same URL for the same filters.</summary>
public static class CourseCatalogUrl
{
    /// <summary>Builds the listing URL for one state.</summary>
    /// <param name="page">The page to link to.</param>
    /// <param name="search">Free text, when any.</param>
    /// <param name="sort">Sort token; the default is left out of the URL.</param>
    /// <param name="categoryId">Selected category, when any.</param>
    /// <param name="instructorProfileId">Selected instructor, when any.</param>
    /// <param name="price">Price mode; all is left out of the URL.</param>
    /// <param name="filters">Generic conditions currently applied.</param>
    /// <returns>The listing URL for the state.</returns>
    public static string Build(
        int page = 1,
        string? search = null,
        string? sort = null,
        long? categoryId = null,
        Guid? instructorProfileId = null,
        string? price = null,
        IReadOnlyList<FilterCondition>? filters = null)
    {
        var query = new StringBuilder();

        void Append(string key, string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return;

            query.Append(query.Length == 0 ? '?' : '&');
            query.Append(key).Append('=').Append(Uri.EscapeDataString(value));
        }

        Append("page", page > 1 ? page.ToString(CultureInfo.InvariantCulture) : null);
        Append("search", search?.Trim());
        Append("sort", sort is null or "newest" ? null : sort);
        Append("category", categoryId?.ToString(CultureInfo.InvariantCulture));
        Append("instructor", instructorProfileId?.ToString());
        Append("price", price is null or "all" ? null : price);

        for (var index = 0; index < (filters?.Count ?? 0); index++)
        {
            var condition = filters![index];

            Append($"filters[{index}].Property", condition.Property);
            Append($"filters[{index}].Operator", condition.Operator.ToString());
            Append($"filters[{index}].Value", condition.Value);
        }

        return "/courses" + query;
    }
}

/// <summary>The public course listing page: the catalog the server read plus every value the sidebar, the search box, the sort box and the generic filter picker currently hold.</summary>
public sealed class CourseCatalogViewModel
{
    /// <summary>The page of courses, the sidebars and the filter fields.</summary>
    public required PublicCourseCatalogDto Catalog { get; init; }

    /// <summary>The page currently shown.</summary>
    public int Page { get; init; } = 1;

    /// <summary>The free text currently searched for.</summary>
    public string? Search { get; init; }

    /// <summary>The sort token currently selected.</summary>
    public string Sort { get; init; } = "newest";

    /// <summary>The category selected in the sidebar, when any.</summary>
    public long? CategoryId { get; init; }

    /// <summary>The instructor selected in the sidebar, when any.</summary>
    public Guid? InstructorProfileId { get; init; }

    /// <summary>all, free or paid.</summary>
    public string Price { get; init; } = "all";

    /// <summary>The generic conditions currently applied.</summary>
    public IReadOnlyList<FilterCondition> Filters { get; init; } = [];

    /// <summary>The total number of published courses, before any filter.</summary>
    public int TotalCount => Catalog.TotalCount;

    /// <summary>Whether any filter narrows the listing at all.</summary>
    public bool HasFilters =>
        !string.IsNullOrWhiteSpace(Search)
        || CategoryId is not null
        || InstructorProfileId is not null
        || Price != "all"
        || Filters.Count > 0;

    /// <summary>The URL of one page of this exact listing.</summary>
    /// <param name="page">The page to link to.</param>
    /// <returns>The URL of the requested page of this listing.</returns>
    public string PageUrl(int page) => Build(page: page);

    /// <summary>The URL of the unfiltered first page.</summary>
    /// <returns>The URL of the unfiltered first page.</returns>
    public string AllUrl() => CourseCatalogUrl.Build();

    /// <summary>The URL with a category selected.</summary>
    /// <param name="categoryId">The category to keep.</param>
    /// <returns>The URL with the category selected.</returns>
    public string CategoryUrl(long categoryId) => Build(categoryId: categoryId, page: 1);

    /// <summary>The URL with the category filter removed.</summary>
    /// <returns>The URL without the category filter.</returns>
    public string ClearCategoryUrl() => Build(clearCategory: true, page: 1);

    /// <summary>The URL with an instructor selected.</summary>
    /// <param name="instructorProfileId">The instructor to keep.</param>
    /// <returns>The URL with the instructor selected.</returns>
    public string InstructorUrl(Guid instructorProfileId) =>
        Build(instructorProfileId: instructorProfileId, page: 1);

    /// <summary>The URL with the instructor filter removed.</summary>
    /// <returns>The URL without the instructor filter.</returns>
    public string ClearInstructorUrl() => Build(clearInstructor: true, page: 1);

    /// <summary>The URL with a price mode selected.</summary>
    /// <param name="price">free or paid.</param>
    /// <returns>The URL with the price mode selected.</returns>
    public string PriceUrl(string price) => Build(price: price, page: 1);

    /// <summary>The URL with all generic conditions removed.</summary>
    /// <returns>The URL with every generic condition removed.</returns>
    public string ClearFiltersUrl() => Build(filters: [], page: 1);

    /// <summary>The URL without one generic condition.</summary>
    /// <param name="index">Position of the condition to drop.</param>
    /// <returns>The URL without the condition at that position.</returns>
    public string RemoveFilterUrl(int index) =>
        Build(filters: [.. Filters.Where((_, position) => position != index)], page: 1);

    /// <summary>Composes the query string of the listing from the current state and the overrides.</summary>
    /// <param name="page">The page.</param>
    /// <param name="categoryId">The category id.</param>
    /// <param name="instructorProfileId">The instructor profile id.</param>
    /// <param name="price">The price.</param>
    /// <param name="filters">Conditions built by the filter picker.</param>
    /// <param name="clearCategory">The clear category.</param>
    /// <param name="clearInstructor">The clear instructor.</param>
    /// <returns>The query string for the state.</returns>
    private string Build(
        int page = 1,
        long? categoryId = null,
        Guid? instructorProfileId = null,
        string? price = null,
        IReadOnlyList<FilterCondition>? filters = null,
        bool clearCategory = false,
        bool clearInstructor = false) =>
        CourseCatalogUrl.Build(
            page,
            Search,
            Sort,
            clearCategory ? null : categoryId ?? CategoryId,
            clearInstructor ? null : instructorProfileId ?? InstructorProfileId,
            price ?? Price,
            filters ?? Filters);
}

/// <summary>The public course page.</summary>
public sealed class CourseDetailsViewModel
{
    /// <summary>Everything the page renders, already authorized on the server.</summary>
    public required PublicCoursePageDto Page { get; init; }

    /// <summary>The course's comments, already ordered as a thread.</summary>
    public IReadOnlyList<PublicCommentThreadItemDto> Comments { get; init; } = [];
}
