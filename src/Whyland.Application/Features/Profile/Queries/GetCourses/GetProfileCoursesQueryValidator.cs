namespace Whyland.Application.Features.Profile.Queries.GetCourses;

/// <summary>Validates <see cref="GetProfileCoursesQuery"/> before the purchases are read.</summary>
public sealed class GetProfileCoursesQueryValidator : AbstractValidator<GetProfileCoursesQuery>
{
    /// <summary>Configures the validation rules for the account identifier.</summary>
    /// <returns>The resulting value.</returns>
    public GetProfileCoursesQueryValidator()
    {
        RuleFor(x => x.UserId.Value)
            .WhylandRequired()
            .WithName("کاربر");
    }
}
