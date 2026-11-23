using Whyland.Shared.Filters;

namespace Whyland.Application.Features.Admin.Comments.Queries.GetFilterFields;

/// <summary>
/// Describes every comment field the table can be filtered or sorted on, so the filter picker is
/// built from the model instead of being hand-written per field.
/// </summary>
public sealed record GetCommentFilterFieldsQuery : IQuery<IReadOnlyList<FilterFieldDto>>;
