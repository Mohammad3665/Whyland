using Whyland.Domain.Model.Identity.UserProfile.Errors;

namespace Whyland.Application.Features.Profile.Commands.UpdateProfile;

/// <summary>Validates the edit-profile form against the same field rules the admin account form uses, so one account cannot store a value through its own page that the panel would refuse.</summary>
public sealed class UpdateProfileCommandValidator : AbstractValidator<UpdateProfileCommand>
{
    /// <summary>Configures the validation rules for every editable profile field.</summary>
    /// <returns>The resulting value.</returns>
    public UpdateProfileCommandValidator()
    {
        RuleFor(x => x.FirstName)
            .WhylandRequired()
            .WhylandMaxLen(User.MaxFirstNameLength)
            .WithName("نام");

        RuleFor(x => x.LastName)
            .WhylandRequired()
            .WhylandMaxLen(User.MaxLastNameLength)
            .WithName("نام خانوادگی");

        RuleFor(x => x.Email)
            .EmailAddress()
                .WithMessage("ایمیل معتبر وارد کنید.")
                .When(x => !string.IsNullOrWhiteSpace(x.Email))
            .WithName("ایمیل");

        RuleFor(x => x.BirthDate)
            // A date after today is not a birth date; the entity checks the same rule, so the
            // message reaches the form instead of only the log.
            .Must(date => date is null || date <= DateOnly.FromDateTime(DateTime.UtcNow))
                .WithMessage("تاریخ تولد نمی‌تواند در آینده باشد.")
                .OverridePropertyName(nameof(UserProfile.BirthDate))
            .WithName("تاریخ تولد");
    }
}
