namespace Whyland.Application.Features.Admin.Commerce.Coupons.Commands.Create;

/// <summary>Handles <see cref="CreateCouponCommand"/> by refusing a duplicate code, building the coupon through the aggregate and persisting it.</summary>
/// <param name="unitOfWork">The unit of work providing coupon persistence.</param>
public sealed class CreateCouponCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<CreateCouponCommand, CouponId>
{
    /// <summary>Creates the coupon, or returns the reason it was refused.</summary>
    /// <param name="command">The values submitted in the create modal.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result holding the coupon id, or the reason the operation failed.</returns>
    public async Task<Result<CouponId>> Handle(CreateCouponCommand command, CancellationToken ct)
    {
        // The code is normalized before the lookup, so «welcome10» and «WELCOME10» are the same code
        // here exactly as they are at checkout.
        var normalized = Coupon.NormalizeCode(command.Code);

        if (await unitOfWork.CouponCommandRepository.CodeExistsAsync(normalized, null, ct))
            return CouponErrors.DuplicateCode(normalized);

        var created = Coupon.Create(
            normalized,
            command.Type,
            command.Value,
            command.MinOrderAmount,
            command.UsageLimit,
            CouponSchedule.StartUtc(command.StartDate),
            CouponSchedule.EndUtc(command.EndDate),
            command.IsActive);

        if (created.IsFailure)
            return created.Error;

        await unitOfWork.CouponCommandRepository.AddAsync(created.Data!, ct);

        var saved = await unitOfWork.SaveAsync(ct);

        return saved.IsFailure ? CouponErrors.CreateFailed() : created.Data!.Id;
    }
}
