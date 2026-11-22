using Whyland.Shared.Dtos.Catalog.PublicCourse;

namespace Whyland.Application.Features.Public.Catalog.Queries.GetCourseCatalog;

/// <summary>
/// Handles <see cref="GetCourseCatalogQuery"/> by reading a page of published courses and the
/// sidebars the same page draws, then describing the filter fields from those entries.
/// </summary>
/// <remarks>
/// A page past the end is answered with the last real page instead of an empty grid, which is what a
/// stale bookmark or a removed filter would otherwise produce.
/// </remarks>
/// <param name="unitOfWork">Gives access to the public catalog read repository.</param>
public sealed class GetCourseCatalogQueryHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<GetCourseCatalogQuery, PublicCourseCatalogDto>
{
    /// <summary>Reads the page and its sidebars.</summary>
    /// <param name="query">The requested page and filters.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The catalog page, or an error when the read fails.</returns>
    public async Task<Result<PublicCourseCatalogDto>> Handle(
        GetCourseCatalogQuery query,
        CancellationToken ct)
    {
        var repository = unitOfWork.PublicCourseQueryRepository;

        var criteria = new PublicCourseCatalogCriteria(
            PublicCourseCatalogOptions.NormalizePage(query.Page),
            PublicCourseCatalogOptions.PageSize,
            string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(),
            PublicCourseCatalogOptions.NormalizeSort(query.Sort),
            query.CategoryId is > 0 ? query.CategoryId : null,
            query.InstructorProfileId == Guid.Empty ? null : query.InstructorProfileId,
            PublicCourseCatalogOptions.NormalizePriceMode(query.Price),
            query.Filters);

        var courses = await repository.GetCatalogAsync(criteria, ct);

        // The count is known only after the read; asking again for the last real page keeps the URL
        // honest without a second count statement.
        if (courses.TotalPages > 0 && courses.Page > courses.TotalPages)
            courses = await repository.GetCatalogAsync(criteria with { Page = courses.TotalPages }, ct);

        var sidebar = await repository.GetCatalogSidebarAsync(ct);

        return new PublicCourseCatalogDto(
            courses,
            sidebar.Categories,
            sidebar.Instructors,
            sidebar.FreeCount,
            sidebar.PaidCount,
            sidebar.TotalCount,
            PublicCourseCatalogOptions.BuildFilterFields(sidebar));
    }
}
