using System.Linq.Expressions;

namespace Whyland.Infrastructure.Persistence.Conventions;

/// <summary>A value converter that translates strongly-typed IDs to their underlying primitive value (and vice versa) so EF Core can persist and materialize them correctly.</summary>
/// <typeparam name="TId">The strongly-typed ID type (must be a struct implementing <see cref="IStronglyTypedId{TValue}"/>).</typeparam>
/// <typeparam name="TValue">The underlying primitive type (e.g. int, Guid, long).</typeparam>
public sealed class StronglyTypedIdConverter<TId, TValue>() 
    : ValueConverter<TId, TValue>(CreateToProviderExpression(), CreateFromProviderExpression())
    where TId : struct, IStronglyTypedId<TValue>
{
    /// <summary>Builds the expression used to convert <typeparamref name="TId"/> to <typeparamref name="TValue"/> when writing to the database. Equivalent to: <c>id => id.Value</c>.</summary>
    /// <returns>The expression converting the identifier to its raw value.</returns>
    private static Expression<Func<TId, TValue>> CreateToProviderExpression()
        => id => id.Value;

    /// <summary>Builds the expression used to convert <typeparamref name="TValue"/> back to <typeparamref name="TId"/> when reading from the database.</summary>
    /// <exception cref="InvalidOperationException">
    /// Thrown when <typeparamref name="TId"/> does not declare a constructor accepting <typeparamref name="TValue"/>.
    /// </exception>
    /// <returns>The expression converting the raw value back to the identifier.</returns>
    private static Expression<Func<TValue, TId>> CreateFromProviderExpression()
    {
        // Locate the constructor that accepts the underlying value type via reflection.
        var constructor = typeof(TId).GetConstructor([typeof(TValue)])
                          ?? throw new InvalidOperationException(
                              $"Type '{typeof(TId).Name}' must have a constructor accepting '{typeof(TValue).Name}'.");

        // Build the expression body: new TId(value)
        var value = Expression.Parameter(typeof(TValue), "value");
        var body = Expression.New(constructor, value);

        return Expression.Lambda<Func<TValue, TId>>(body, value);
    }
}
