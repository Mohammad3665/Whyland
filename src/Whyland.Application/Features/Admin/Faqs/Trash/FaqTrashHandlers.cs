using Microsoft.EntityFrameworkCore;

using Whyland.Domain.Model.Content.Faq.Errors;
using Whyland.Shared.Dtos.Content.Faq;

namespace Whyland.Application.Features.Admin.Faqs.Trash;

/// <summary>Returns the soft-deleted FAQs.</summary>
public sealed record GetDeletedFaqsQuery : IQuery<IReadOnlyList<FaqTrashItemDto>>;

/// <summary>Handles <see cref="GetDeletedFaqsQuery"/>.</summary>
public sealed class GetDeletedFaqsQueryHandler(
    IUnitOfWork unitOfWork,
    ILogger<GetDeletedFaqsQueryHandler> logger)
    : IQueryHandler<GetDeletedFaqsQuery, IReadOnlyList<FaqTrashItemDto>>
{
    /// <summary>Handles <see cref="GetDeletedFaqsQuery"/>.</summary>
    /// <param name="query">The request to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result holding the iread only list, or the reason the operation failed.</returns>
    public async Task<Result<IReadOnlyList<FaqTrashItemDto>>> Handle(
        GetDeletedFaqsQuery query, CancellationToken ct)
    {
        try
        {
            var rows = await unitOfWork.FaqQueryRepository.GetDeletedAsync(ct);
            return Result<IReadOnlyList<FaqTrashItemDto>>.Success(rows);
        }
        catch (Exception ex)
        {
            if (ex is OperationCanceledException)
                throw;

            logger.LogError(ex, "Reading the FAQ trash failed.");
            return Result<IReadOnlyList<FaqTrashItemDto>>.Failure(FaqErrors.ListFailed());
        }
    }
}

/// <summary>Brings a trashed FAQ back to the live list.</summary>
/// <param name="Id">The FAQ to restore.</param>
public sealed record RestoreFaqCommand(FaqId Id) : ICommand;

/// <summary>Restores a FAQ.</summary>
public sealed class RestoreFaqCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<RestoreFaqCommand>
{
    /// <summary>Handles <see cref="RestoreFaqCommand"/>.</summary>
    /// <param name="command">The request to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result, or the reason the operation failed.</returns>
    public async Task<Result> Handle(RestoreFaqCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.FaqCommandRepository;

        var faq = await repository.GetDeletedByIdAsync(command.Id, ct);
        if (faq is null)
            return FaqErrors.NotFound(command.Id);

        try
        {
            repository.Restore(faq);

            // First save clears the stamp so the compaction counts the row as live again.
            await unitOfWork.SaveAsync(ct);

            await repository.RenumberAsync(ct);
            await unitOfWork.SaveAsync(ct);
            return Result.Success();
        }
        catch (DbUpdateException)
        {
            return FaqErrors.RestoreFailed();
        }
    }
}

/// <summary>Permanently deletes a trashed FAQ.</summary>
/// <param name="Id">The FAQ to purge.</param>
public sealed record PurgeFaqCommand(FaqId Id) : ICommand;

/// <summary>Removes the FAQ row for good.</summary>
public sealed class PurgeFaqCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<PurgeFaqCommand>
{
    /// <summary>Handles <see cref="PurgeFaqCommand"/>.</summary>
    /// <param name="command">The request to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result, or the reason the operation failed.</returns>
    public async Task<Result> Handle(PurgeFaqCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.FaqCommandRepository;

        var faq = await repository.GetDeletedByIdAsync(command.Id, ct);
        if (faq is null)
            return FaqErrors.NotFound(command.Id);

        repository.Purge(faq);

        try
        {
            await unitOfWork.SaveAsync(ct);

            await repository.RenumberAsync(ct);
            await unitOfWork.SaveAsync(ct);
            return Result.Success();
        }
        catch (DbUpdateException)
        {
            return FaqErrors.PurgeFailed();
        }
    }
}
