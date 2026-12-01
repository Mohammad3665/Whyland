using Whyland.Application.Common.Abstractions.UnitOfWork;
using Whyland.Shared.Dtos.Content.PublicHome;

namespace Whyland.Application.Features.Public.Content.Queries.GetHomePage;

/// <summary>Reads the parts of the landing page that come from the database.</summary>
public sealed record GetHomePageQuery : IQuery<PublicHomePageDto>;
