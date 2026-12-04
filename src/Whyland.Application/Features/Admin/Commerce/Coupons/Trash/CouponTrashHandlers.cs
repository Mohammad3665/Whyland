using Microsoft.EntityFrameworkCore;
using Whyland.Domain.Model.Commerce.Coupon.Errors;

namespace Whyland.Application.Features.Admin.Commerce.Coupons.Trash;

/// <summary>Returns the soft-deleted discount coupons.</summary>
public sealed record GetDeletedCouponsQuery : IQuery<IReadOnlyList<CouponTrashItemDto>>;

/// <summary>Handles <see cref="GetDeletedCouponsQuery"/> through the Dapper query repository.</summary>
public sealed class GetDeletedCouponsQueryHandler(
    IUnitOfWork unitOfWork,
    ILogger<GetDeletedCouponsQueryHandler> logger)
    : IQueryHandler<GetDeletedCouponsQuery, IReadOnlyList<CouponTrashItemDto>>
{
    /// <summary>Handles <see cref="GetDeletedCouponsQuery"/>.</summary>
    /// <param name="query">The request to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result holding the iread only list, or the reason the operation failed.</returns>
    public async Task<Result<IReadOnlyList<CouponTrashItemDto>>> Handle(
        GetDeletedCouponsQuery query,
        CancellationToken ct)
    {
        try
        {
            var rows = await unitOfWork.CouponQueryRepository.GetDeletedAsync(ct);
            return Result<IReadOnlyList<CouponTrashItemDto>>.Success(rows);
        }
        catch (Exception ex)
        {
            if (ex is OperationCanceledException)
                throw;

            logger.LogError(ex, "Reading the coupon trash failed.");
            return Result<IReadOnlyList<CouponTrashItemDto>>.Failure(CouponErrors.TrashListFailed());
        }
    }
}

/// <summary>Brings a trashed coupon back to the live list.</summary>
/// <param name="Id">The coupon to restore.</param>
public sealed record RestoreCouponCommand(CouponId Id) : ICommand;

/// <summary>Restores a coupon when its normalized code is not held by another live coupon.</summary>
public sealed class RestoreCouponCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<RestoreCouponCommand>
{
    /// <summary>Handles <see cref="RestoreCouponCommand"/>.</summary>
    /// <param name="command">The request to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result, or the reason the operation failed.</returns>
    public async Task<Result> Handle(RestoreCouponCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.CouponCommandRepository;

        var coupon = await repository.GetDeletedByIdAsync(command.Id, ct);
        if (coupon is null)
            return CouponErrors.NotFound(command.Id);

        if (await repository.CodeExistsAsync(coupon.Code, coupon.Id, ct))
            return CouponErrors.RestoreCodeTaken(coupon.Code);

        repository.Restore(coupon);

        try
        {
            await unitOfWork.SaveAsync(ct);
            return Result.Success();
        }
        catch (DbUpdateException)
        {
            return CouponErrors.RestoreFailed();
        }
    }
}

/// <summary>Permanently deletes a trashed coupon when no historical order references it.</summary>
/// <param name="Id">The coupon to purge.</param>
public sealed record PurgeCouponCommand(CouponId Id) : ICommand;

/// <summary>Removes an unused trashed coupon permanently from the database.</summary>
public sealed class PurgeCouponCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<PurgeCouponCommand>
{
    /// <summary>Handles <see cref="PurgeCouponCommand"/>.</summary>
    /// <param name="command">The request to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result, or the reason the operation failed.</returns>
    public async Task<Result> Handle(PurgeCouponCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.CouponCommandRepository;

        var coupon = await repository.GetDeletedByIdAsync(command.Id, ct);
        if (coupon is null)
            return CouponErrors.NotFound(command.Id);

        if (coupon.UsedCount > 0 || await repository.HasOrdersAsync(coupon.Id, ct))
            return CouponErrors.PurgeUsedCoupon();

        repository.Purge(coupon);

        try
        {
            await unitOfWork.SaveAsync(ct);
            return Result.Success();
        }
        catch (DbUpdateException)
        {
            return CouponErrors.PurgeFailed();
        }
    }
}
