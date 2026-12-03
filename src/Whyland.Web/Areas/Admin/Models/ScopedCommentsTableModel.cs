namespace Whyland.Web.Areas.Admin.Models;

/// <summary>
/// Configuration passed to the shared scoped comment DataTable and trash table partials.
/// </summary>
/// <param name="ScopeParam">Query/route key identifying the parent target (<c>courseId</c> or <c>blogPostId</c>).</param>
/// <param name="ScopeId">Identifier of the course or blog post whose comments are shown.</param>
/// <param name="TargetLabel">Localized Persian label of the target kind («دوره» or «مقاله»).</param>
public sealed record ScopedCommentsTableModel(
    string ScopeParam,
    long ScopeId,
    string TargetLabel);
