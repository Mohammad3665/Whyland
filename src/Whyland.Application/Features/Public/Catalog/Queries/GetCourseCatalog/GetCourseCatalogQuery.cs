using Whyland.Shared.Dtos.Catalog.PublicCourse;
using Whyland.Shared.Filters;

namespace Whyland.Application.Features.Public.Catalog.Queries.GetCourseCatalog;

/// <summary>
/// Reads one page of the public course listing: the filters the sidebar and the sort box set, the
/// free text of the search box and the conditions the generic picker built.
/// </summary>
/// <param name="Page">One-based page number; out-of-range numbers settle on the last real page.</param>
/// <param name="Search">Text matched against the course name and the short description.</param>
/// <param name="Sort">newest, oldest, cheapest, expensive or popular.</param>
/// <param name="CategoryId">Category selected in the sidebar.</param>
/// <param name="InstructorProfileId">Instructor selected in the sidebar.</param>
/// <param name="Price">all, free or paid.</param>
/// <param name="Filters">Generic field/operator/value conditions from the picker.</param>
public sealed record GetCourseCatalogQuery(
    int Page = 1,
    string? Search = null,
    string? Sort = null,
    long? CategoryId = null,
    Guid? InstructorProfileId = null,
    string? Price = null,
    IReadOnlyList<FilterCondition>? Filters = null) : IQuery<PublicCourseCatalogDto>;
