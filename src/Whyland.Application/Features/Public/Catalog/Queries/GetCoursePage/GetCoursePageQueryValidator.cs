namespace Whyland.Application.Features.Public.Catalog.Queries.GetCoursePage;

/// <summary>Validates the shape of a course page request before it reaches the repository.</summary>
public sealed class GetCoursePageQueryValidator : AbstractValidator<GetCoursePageQuery>
{
    /// <summary>Configures the bounds of the slug and the optional episode.</summary>
    /// <returns>The resulting value.</returns>
    public GetCoursePageQueryValidator()
    {
        RuleFor(x => x.Slug)
            .NotEmpty()
            .MaximumLength(300)
            .WithName("نشانی دوره");

        RuleFor(x => x.EpisodeId)
            .Must(id => id is null or > 0)
            .WithMessage("شناسهٔ قسمت نامعتبر است.");
    }
}
