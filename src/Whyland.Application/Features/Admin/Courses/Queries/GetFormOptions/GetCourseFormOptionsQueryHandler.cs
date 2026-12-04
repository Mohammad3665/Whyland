using Whyland.Shared.Dtos.Catalog.Course;

namespace Whyland.Application.Features.Admin.Courses.Queries.GetFormOptions;

/// <summary>Handles <see cref="GetCourseFormOptionsQuery"/> through the query repository.</summary>
public sealed class GetCourseFormOptionsQueryHandler(
    IUnitOfWork unitOfWork,
    ILogger<GetCourseFormOptionsQueryHandler> logger) :
    IQueryHandler<GetCourseFormOptionsQuery, CourseFormOptionsDto>
{
    /// <summary>Returns both option lists, or an unexpected error when the read fails.</summary>
    /// <param name="query">The query to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result holding the course form options, or the reason the operation failed.</returns>
    public async Task<Result<CourseFormOptionsDto>> Handle(
        GetCourseFormOptionsQuery query,
        CancellationToken ct)
    {
        try
        {
            var options = await unitOfWork.CourseQueryRepository.GetFormOptionsAsync(ct);
            return Result<CourseFormOptionsDto>.Success(options);
        }
        catch (Exception ex)
        {
            if (ex is OperationCanceledException)
                throw;

            logger.LogError(ex, "Reading course form options failed.");
            return Result<CourseFormOptionsDto>.Failure(CourseErrors.OptionsFailed());
        }
    }
}
