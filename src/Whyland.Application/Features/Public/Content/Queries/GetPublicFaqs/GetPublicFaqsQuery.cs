namespace Whyland.Application.Features.Public.Content.Queries.GetPublicFaqs;

/// <summary>Reads the active site FAQs in display order.</summary>
public sealed record GetPublicFaqsQuery : IQuery<IReadOnlyList<FaqPublicItemDto>>;
