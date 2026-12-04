namespace Whyland.Application.Features.Admin.Faqs.Queries.GetById;

/// <summary>Validates <see cref="GetFaqByIdQuery"/> before executing the lookup.</summary>
public sealed class GetFaqByIdQueryValidator : AbstractValidator<GetFaqByIdQuery>
{
    /// <summary>Defines the validation rules for <see cref="GetFaqByIdQuery"/>.</summary>
    /// <returns>The resulting value.</returns>
    public GetFaqByIdQueryValidator()
    {
        RuleFor(x => x.Id.Value)
            .WhylandGreaterThan(0)
            .WithName("شناسه سوال");
    }
}
