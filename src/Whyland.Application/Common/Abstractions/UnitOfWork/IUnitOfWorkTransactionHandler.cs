namespace Whyland.Application.Common.Abstractions.UnitOfWork;

/// <summary>Handles transactional operations across multiple repositories using Unit of Work pattern.</summary>
/// <remarks>Work runs in one transaction that commits together or rolls back entirely.</remarks>
public interface IUnitOfWorkTransactionHandler : IAsyncDisposable
{
    /// <summary>Executes multiple operations within a transaction that return a <see cref="Result"/>.</summary>
    /// <param name="action">The async function containing repository operations to execute.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A Result indicating success or failure of the transaction.</returns>
    Task<Result> ExecuteAsync(Func<IUnitOfWork, CancellationToken, Task<Result>> action, CancellationToken cancellationToken = default);

    /// <summary>Executes multiple operations within a transaction that return a <see cref="Result{T}"/>.</summary>
    /// <typeparam name="T">The type of data returned on success.</typeparam>
    /// <param name="action">The async function containing repository operations to execute.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A Result containing the data on success, or error on failure.</returns>
    Task<Result<T>> ExecuteAsync<T>(Func<IUnitOfWork, CancellationToken, Task<Result<T>>> action, CancellationToken cancellationToken = default);
}
