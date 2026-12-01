using Whyland.Application.Common.Abstractions.UnitOfWork;
using Whyland.Application.Features.Public.Catalog;
using Whyland.Shared.Dtos.Catalog.PublicCourse;
using Whyland.Shared.Dtos.Content.PublicHome;

namespace Whyland.Application.Features.Public.Content.Queries.GetHomePage;

/// <summary>
/// Handles <see cref="GetHomePageQuery"/> by reading the category strip, the promoted courses and
/// the newest articles from their own read repositories.
/// </summary>
/// <remarks>
/// The featured strip falls back to the newest courses when nothing is promoted, so a fresh install
/// shows real courses instead of an empty row.
/// </remarks>
/// <param name="unitOfWork">Gives access to the public catalog and blog read repositories.</param>
public sealed class GetHomePageQueryHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<GetHomePageQuery, PublicHomePageDto>
{
    /// <summary>How many cards each landing-page strip shows.</summary>
    private const int CardCount = 6;

    /// <summary>How many category cards the strip shows.</summary>
    private const int CategoryCount = 10;

    /// <summary>Reads the landing page strips.</summary>
    /// <param name="query">The query.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The strips, or an error when a read fails.</returns>
    public async Task<Result<PublicHomePageDto>> Handle(GetHomePageQuery query, CancellationToken ct)
    {
        var catalog = unitOfWork.PublicCourseQueryRepository;

        var sidebar = await catalog.GetCatalogSidebarAsync(ct);

        var featuredCriteria = new PublicCourseCatalogCriteria(
            1, CardCount, null, "popular", null, null, null,
            [new FilterCondition { Property = "IsFeatured", Operator = FilterOperator.Equals, Value = "true" }]);

        var featured = await catalog.GetCatalogAsync(featuredCriteria, ct);

        if (featured.Items.Count == 0)
            featured = await catalog.GetCatalogAsync(featuredCriteria with { Filters = null }, ct);

        var latestPosts = await unitOfWork.PublicBlogQueryRepository.GetRecentAsync(CardCount, ct);

        return new PublicHomePageDto(
            [.. sidebar.Categories.Take(CategoryCount)],
            featured.Items,
            latestPosts);
    }
}
