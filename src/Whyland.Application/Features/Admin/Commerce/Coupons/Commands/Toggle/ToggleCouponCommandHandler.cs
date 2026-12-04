namespace Whyland.Application.Features.Admin.Commerce.Coupons.Commands.Toggle;

/// <summary>Handles <see cref="ToggleCouponCommand"/> by flipping the coupon's enabled flag through the aggregate.</summary>
/// <param name="unitOfWork">The unit of work providing coupon persistence.</param>
public sealed class ToggleCouponCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<ToggleCouponCommand>
{
    /// <summary>Enables or disables the coupon, or returns the reason it was refused.</summary>
    /// <param name="command">The coupon and the state to move it to.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result, or the reason the operation failed.</returns>
    public async Task<Result> Handle(ToggleCouponCommand command, CancellationToken ct)
    {
        var coupon = await unitOfWork.CouponCommandRepository.GetForUpdateAsync(command.Id, ct);

        if (coupon is null)
            return CouponErrors.NotFound(command.Id);

        var toggled = coupon.SetActive(command.IsActive);

        if (toggled.IsFailure)
            return toggled.Error;

        unitOfWork.CouponCommandRepository.Update(coupon);

        var saved = await unitOfWork.SaveAsync(ct);

        return saved.IsFailure ? CouponErrors.UpdateFailed() : Result.Success();
    }
}
