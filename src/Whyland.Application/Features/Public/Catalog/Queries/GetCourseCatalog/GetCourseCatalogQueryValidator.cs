namespace Whyland.Application.Features.Public.Catalog.Queries.GetCourseCatalog;

/// <summary>Keeps the bounds of a public listing request sane before it reaches the repository: the page and the free text have limits, while the sort, price and field conditions are normalized instead of rejected, because a stale link must still render a page.</summary>
public sealed class GetCourseCatalogQueryValidator : AbstractValidator<GetCourseCatalogQuery>
{
    /// <summary>Configures the bounds.</summary>
    /// <returns>The resulting value.</returns>
    public GetCourseCatalogQueryValidator()
    {
        RuleFor(x => x.Page)
            .WhylandGreaterThan(0)
            .WithName("شماره صفحه");

        RuleFor(x => x.Search)
            .MaximumLength(200)
            .WithName("جستجو");

        RuleFor(x => x.Filters)
            .Must(filters => filters is null || filters.Count <= 10)
            .WithMessage("حداکثر ۱۰ شرط فیلتر مجاز است.");
    }
}
