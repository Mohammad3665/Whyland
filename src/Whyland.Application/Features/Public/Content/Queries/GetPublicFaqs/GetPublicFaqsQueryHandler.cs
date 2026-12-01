using Whyland.Application.Common.Abstractions.UnitOfWork;

namespace Whyland.Application.Features.Public.Content.Queries.GetPublicFaqs;

/// <summary>
/// Handles <see cref="GetPublicFaqsQuery"/> by reading the active FAQs the admin manages, already
/// ordered by their display weight.
/// </summary>
/// <param name="unitOfWork">Gives access to the FAQ read repository.</param>
public sealed class GetPublicFaqsQueryHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<GetPublicFaqsQuery, IReadOnlyList<FaqPublicItemDto>>
{
    /// <summary>Reads the FAQ list.</summary>
    /// <param name="query">The query.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The ordered list, or an error when the read fails.</returns>
    public async Task<Result<IReadOnlyList<FaqPublicItemDto>>> Handle(
        GetPublicFaqsQuery query,
        CancellationToken ct)
    {
        var faqs = await unitOfWork.FaqQueryRepository.GetActiveListAsync(ct);
        return Result<IReadOnlyList<FaqPublicItemDto>>.Success(faqs);
    }
}
