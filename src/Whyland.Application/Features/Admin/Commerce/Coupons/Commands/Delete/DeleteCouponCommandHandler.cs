namespace Whyland.Application.Features.Admin.Commerce.Coupons.Commands.Delete;

/// <summary>Handles <see cref="DeleteCouponCommand"/> by soft-deleting the coupon, so the orders that used it keep their history and the code returns to the unique index.</summary>
/// <param name="unitOfWork">The unit of work providing coupon persistence.</param>
public sealed class DeleteCouponCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<DeleteCouponCommand>
{
    /// <summary>Soft-deletes the coupon, or returns the reason it was refused.</summary>
    /// <param name="command">The coupon to remove.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result, or the reason the operation failed.</returns>
    public async Task<Result> Handle(DeleteCouponCommand command, CancellationToken ct)
    {
        var coupon = await unitOfWork.CouponCommandRepository.GetForUpdateAsync(command.Id, ct);

        if (coupon is null)
            return CouponErrors.NotFound(command.Id);

        unitOfWork.CouponCommandRepository.SoftDelete(coupon);

        var saved = await unitOfWork.SaveAsync(ct);

        return saved.IsFailure ? CouponErrors.SoftDeleteFailed() : Result.Success();
    }
}
