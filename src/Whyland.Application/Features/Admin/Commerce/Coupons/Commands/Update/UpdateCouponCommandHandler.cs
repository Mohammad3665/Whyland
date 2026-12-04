namespace Whyland.Application.Features.Admin.Commerce.Coupons.Commands.Update;

/// <summary>Handles <see cref="UpdateCouponCommand"/> by loading the tracked coupon, applying the edit through the aggregate and saving it.</summary>
/// <param name="unitOfWork">The unit of work providing coupon persistence.</param>
public sealed class UpdateCouponCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateCouponCommand>
{
    /// <summary>Updates the coupon, or returns the reason it was refused.</summary>
    /// <param name="command">The values submitted in the edit modal.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result, or the reason the operation failed.</returns>
    public async Task<Result> Handle(UpdateCouponCommand command, CancellationToken ct)
    {
        var coupon = await unitOfWork.CouponCommandRepository.GetForUpdateAsync(command.Id, ct);

        if (coupon is null)
            return CouponErrors.NotFound(command.Id);

        var normalized = Coupon.NormalizeCode(command.Code);

        // A second coupon may not take the code, but the row being edited keeps its own.
        if (await unitOfWork.CouponCommandRepository.CodeExistsAsync(normalized, command.Id, ct))
            return CouponErrors.DuplicateCode(normalized);

        var updated = coupon.Update(
            normalized,
            command.Type,
            command.Value,
            command.MinOrderAmount,
            command.UsageLimit,
            CouponSchedule.StartUtc(command.StartDate),
            CouponSchedule.EndUtc(command.EndDate),
            command.IsActive);

        if (updated.IsFailure)
            return updated.Error;

        unitOfWork.CouponCommandRepository.Update(coupon);

        var saved = await unitOfWork.SaveAsync(ct);

        return saved.IsFailure ? CouponErrors.UpdateFailed() : Result.Success();
    }
}
