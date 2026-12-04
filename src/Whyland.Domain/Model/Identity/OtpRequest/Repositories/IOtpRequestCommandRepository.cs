using Whyland.Domain.Model.Identity.OtpRequest.Enums;

using OtpRequestEntity = Whyland.Domain.Model.Identity.OtpRequest.Entities.OtpRequest;

namespace Whyland.Domain.Model.Identity.OtpRequest.Repositories;

/// <summary>Command-side repository for the OtpRequest aggregate. Backed by EF Core (change tracking); persistence goes through IUnitOfWork.SaveAsync() — this interface never saves on its own.</summary>
public interface IOtpRequestCommandRepository
{
    /// <summary>Stages a new OTP request; persisted on SaveAsync.</summary>
    /// <param name="request">The OTP request entity to add.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    Task AddAsync(OtpRequestEntity request, CancellationToken ct = default);

    /// <summary>Returns the most recent *usable* OTP of one purpose for a phone number: not used, not expired, and with attempts remaining.</summary>
    /// <param name="phoneNumber">The phone number the OTP was issued to.</param>
    /// <param name="purpose">The OTP purpose (e.g. login, binding) used to scope the lookup.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    Task<OtpRequestEntity?> GetLatestUsableAsync(
        string phoneNumber,
        OtpPurpose purpose,
        CancellationToken ct = default);

    /// <summary>Returns the newest OTP row of one purpose for a phone number, used or expired.</summary>
    /// <param name="phoneNumber">The phone number whose latest OTP row is read.</param>
    /// <param name="purpose">The OTP purpose (e.g. login, binding) used to scope the lookup.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    Task<OtpRequestEntity?> GetLatestAsync(
        string phoneNumber,
        OtpPurpose purpose,
        CancellationToken ct = default);
}
