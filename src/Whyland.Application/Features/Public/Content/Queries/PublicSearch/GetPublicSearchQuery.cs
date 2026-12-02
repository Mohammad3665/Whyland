using Whyland.Shared.Dtos.Public.Search;

namespace Whyland.Application.Features.Public.Content.Queries.PublicSearch;

/// <summary>
/// Query executing a live public autocomplete search over published courses and/or blog posts.
/// </summary>
/// <param name="Query">Raw search keyword entered by the website visitor.</param>
/// <param name="Scope">Requested target scope (<see cref="PublicSearchScopes"/>).</param>
/// <param name="LimitPerType">Maximum suggestions returned per section (defaults to 6).</param>
public sealed record GetPublicSearchQuery(
    string Query,
    string Scope = PublicSearchScopes.All,
    int LimitPerType = 6) : IQuery<PublicSearchResultDto>;
