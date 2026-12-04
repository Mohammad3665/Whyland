namespace Whyland.Infrastructure.Persistence.Queries;

/// <summary>Comparison a filter can apply to a single column value.</summary>
public enum SqlComparisonType
{
    /// <summary>Matches rows whose value equals the filter value.</summary>
    Equal,
    /// <summary>Matches rows whose value differs from the filter value.</summary>
    NotEqual,
    /// <summary>Matches rows whose value is greater than the filter value.</summary>
    GreaterThan,
    /// <summary>Matches rows whose value is greater than or equal to the filter value.</summary>
    GreaterThanOrEqual,
    /// <summary>Matches rows whose value is less than the filter value.</summary>
    LessThan,
    /// <summary>Matches rows whose value is less than or equal to the filter value.</summary>
    LessThanOrEqual,
}
