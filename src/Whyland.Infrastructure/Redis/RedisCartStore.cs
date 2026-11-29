using System.Text.Json;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using Whyland.Application.Common.Abstractions.Caching;
using Whyland.Domain.Model.Commerce.Cart;
using Whyland.Domain.Model.Commerce.Cart.Errors;

namespace Whyland.Infrastructure.Redis;

/// <summary>
/// Redis implementation of <see cref="ICartStore"/>: every account's cart is one JSON document under
/// <c>{prefix}cart:{userId}</c> (s9.3.2).
/// </summary>
/// <remarks>
/// <para>
/// Unlike the cache adapter, this store does not hide a failed round trip: the cart exists only in
/// Redis, so a write that did not land is reported to the caller instead of being silently dropped.
/// </para>
/// <para>
/// A change reads the document, applies the caller's pure change and writes it back in a transaction
/// conditioned on the value it read. If another request changed the cart in between, the transaction is
/// refused and the whole step is retried, so adding a course in one tab cannot be undone by removing one
/// in another.
/// </para>
/// </remarks>
/// <param name="connection">The shared multiplexer; one connection serves the whole process.</param>
/// <param name="options">Connection prefix and the configured instance name.</param>
public sealed class RedisCartStore(IConnectionMultiplexer connection, IOptions<RedisOptions> options) : ICartStore
{
    /// <summary>How often a refused compare-and-set is retried before the change is reported as failed.</summary>
    private const int MaxWriteAttempts = 5;

    /// <summary>Same JSON casing as the rest of the application, so a stored cart is readable as-is.</summary>
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly IDatabase database = connection.GetDatabase();
    private readonly string prefix = options.Value.InstanceName;

    /// <inheritdoc />
    public async Task<Result<Cart>> GetAsync(UserId userId, CancellationToken ct = default)
    {
        try
        {
            var stored = await database.StringGetAsync(Key(userId));
            return Result<Cart>.Success(Read(stored));
        }
        catch (RedisException)
        {
            return CartErrors.ReadFailed();
        }
    }

    /// <inheritdoc />
    public async Task<Result<Cart>> UpdateAsync(
        UserId userId,
        Func<Cart, Cart> mutate,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(mutate);

        var key = Key(userId);

        for (var attempt = 1; attempt <= MaxWriteAttempts; attempt++)
        {
            try
            {
                var stored = await database.StringGetAsync(key);
                var current = Read(stored);
                var updated = mutate(current);

                // Nothing changed (a repeated add, or removing a line that was already gone): writing
                // would only cost a round trip.
                if (updated.IsEquivalentTo(current))
                    return Result<Cart>.Success(updated);

                var transaction = database.CreateTransaction();

                // Compare-and-set: the write only lands if the document is still exactly what was read.
                transaction.AddCondition(stored.IsNullOrEmpty
                    ? Condition.KeyNotExists(key)
                    : Condition.StringEqual(key, stored));

                _ = transaction.StringSetAsync(key, Serialize(updated));

                if (await transaction.ExecuteAsync())
                    return Result<Cart>.Success(updated);
            }
            catch (RedisException)
            {
                return CartErrors.StorageFailed();
            }
        }

        return CartErrors.StorageFailed();
    }

    /// <inheritdoc />
    public async Task<Result> ClearAsync(UserId userId, CancellationToken ct = default)
    {
        try
        {
            await database.KeyDeleteAsync(Key(userId));
            return Result.Success();
        }
        catch (RedisException)
        {
            return CartErrors.StorageFailed();
        }
    }

    /// <summary>Reads the stored document, treating a missing or unreadable value as an empty cart.</summary>
    /// <param name="stored">The raw value Redis returned.</param>
    private static Cart Read(RedisValue stored)
    {
        if (stored.IsNullOrEmpty)
            return Cart.Empty;

        CartDocument? document;

        try
        {
            document = JsonSerializer.Deserialize<CartDocument>(stored.ToString(), SerializerOptions);
        }
        catch (JsonException)
        {
            // A document written by an older shape is not worth failing a page for; the next write
            // replaces it with the current one.
            return Cart.Empty;
        }

        if (document?.Items is null || document.Items.Count == 0)
            return Cart.Empty;

        var cart = Cart.Empty;

        // The domain keeps one line per course, so a stored duplicate collapses on the way in.
        foreach (var line in document.Items)
            cart = cart.Add(CourseId.From(line.CourseId));

        // Only the code is stored; the discount it grants is recomputed on every read (s9.3.3).
        if (!string.IsNullOrWhiteSpace(document.CouponCode))
            cart = cart.WithCoupon(document.CouponCode);

        return cart;
    }

    /// <summary>Renders the cart as the document Redis holds; only ids and quantity are stored.</summary>
    /// <param name="cart">The cart to store.</param>
    private static string Serialize(Cart cart) =>
        JsonSerializer.Serialize(
            new CartDocument(
                cart.Items.Select(x => new CartLine(x.CourseId.Value, x.Quantity)).ToList(),
                cart.CouponCode),
            SerializerOptions);

    /// <summary>The physical key of one account's cart, prefixed like every other key of this instance.</summary>
    /// <param name="userId">The account the cart belongs to.</param>
    private string Key(UserId userId) => $"{prefix}cart:{userId.Value}";

    /// <summary>The stored shape of a cart: the lines and the optional coupon code (s9.3.3).</summary>
    /// <param name="Items">The stored lines.</param>
    /// <param name="CouponCode">The applied coupon code, or null when none is applied.</param>
    private sealed record CartDocument(List<CartLine> Items, string? CouponCode = null);

    /// <summary>One stored line, kept as primitives so the document never depends on the id wrappers.</summary>
    /// <param name="CourseId">The stored course identifier.</param>
    /// <param name="Quantity">The stored quantity.</param>
    private sealed record CartLine(long CourseId, int Quantity);
}
