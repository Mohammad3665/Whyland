using Whyland.Application.Common.Helpers;
using Whyland.Domain.Model.Catalog.Course.Repositories;
using Whyland.Shared.Dtos.Catalog.PublicCourse;
using Whyland.Shared.Filters;

namespace Whyland.Application.Features.Public.Catalog;

/// <summary>
/// The one place the public catalog settles the paging, sorting and price filters a browser may ask
/// for, so the listing, the pager and the sort box cannot disagree about what a value means.
/// </summary>
public static class PublicCourseCatalogOptions
{
    /// <summary>Rows per page. Six cards fill the template's layout without a half-empty last page.</summary>
    public const int PageSize = 6;

    /// <summary>The sort tokens the listing accepts; the repository maps each to its column.</summary>
    private static readonly string[] Sorts = ["newest", "oldest", "cheapest", "expensive", "popular"];

    /// <summary>The price modes the sidebar links use.</summary>
    private static readonly string[] PriceModes = ["free", "paid"];

    /// <summary>
    /// The names a generic condition may target. The repository registers exactly this set as public
    /// columns, and the controller checks an added condition against it before composing a URL, so a
    /// hand-written filter can never name an identifier, an audit column or another table.
    /// </summary>
    public static IReadOnlySet<string> FilterableProperties => PublicCourseFilterProperties.All;

    /// <summary>Clamps a requested page to one or greater.</summary>
    /// <param name="page">The page the query string asked for.</param>
    public static int NormalizePage(int page) => page < 1 ? 1 : page;

    /// <summary>Maps a requested sort key to a known token, defaulting to newest first.</summary>
    /// <param name="sort">The sort value from the query string.</param>
    public static string NormalizeSort(string? sort)
    {
        var normalized = (sort ?? string.Empty).Trim().ToLowerInvariant();

        return Sorts.Contains(normalized) ? normalized : "newest";
    }

    /// <summary>Maps the price filter to all, free or paid.</summary>
    /// <param name="price">The price value from the query string.</param>
    public static string NormalizePriceMode(string? price)
    {
        var normalized = (price ?? string.Empty).Trim().ToLowerInvariant();

        return PriceModes.Contains(normalized) ? normalized : "all";
    }

    /// <summary>
    /// Describes the fields the public filter picker offers: the properties a visitor actually
    /// filters by, never an identifier, a slug, an audit column or the visibility status. The
    /// category and instructor lists are filled from the sidebar the same page already loaded.
    /// </summary>
    /// <param name="sidebar">The sidebar entries whose ids the list fields select from.</param>
    public static IReadOnlyList<PublicCourseFilterFieldDto> BuildFilterFields(
        PublicCourseCatalogSidebarDto sidebar)
    {
        var flags = new List<PublicCourseFilterOptionDto>
        {
            new("true", "بله"),
            new("false", "خیر"),
        };

        return
        [
            new("Name", "نام دوره", "text", FilterFieldCatalog.Text),
            new("ShortDescription", "توضیح کوتاه", "text", FilterFieldCatalog.Text),
            new("Price", "قیمت", "number", FilterFieldCatalog.Range),
            new("IsFree", "نوع قیمت", "select", FilterFieldCatalog.Equality,
            [
                new("true", "رایگان"),
                new("false", "پولی"),
            ]),
            new("IsFeatured", "ویژه", "select", FilterFieldCatalog.Equality, flags),
            new("IsAmazing", "شگفت‌انگیز", "select", FilterFieldCatalog.Equality, flags),
            new("CategoryId", "دسته‌بندی", "select", FilterFieldCatalog.List,
                [.. sidebar.Categories.Select(x => new PublicCourseFilterOptionDto(
                    x.Id.ToString(System.Globalization.CultureInfo.InvariantCulture), x.Name))]),
            new("InstructorProfileId", "مدرس", "select", FilterFieldCatalog.List,
                [.. sidebar.Instructors.Select(x => new PublicCourseFilterOptionDto(
                    x.Id.ToString(), x.Name))]),
        ];
    }
}
