namespace Whyland.Application.Features.Admin.Episodes.Commands.SetVideoLink;

/// <summary>Validates <see cref="SetEpisodeVideoLinkCommand"/> before the link is stored.</summary>
public sealed class SetEpisodeVideoLinkCommandValidator : AbstractValidator<SetEpisodeVideoLinkCommand>
{
    /// <summary>Configures the validation rules for the episode identifier and the external link.</summary>
    /// <returns>The resulting value.</returns>
    public SetEpisodeVideoLinkCommandValidator()
    {
        RuleFor(x => x.Id.Value)
            .WhylandGreaterThan(0)
            .WithName("شناسه");

        RuleFor(x => x.Url)
            .WhylandRequired()
            .WithName("لینک ویدیو");

        RuleFor(x => x.Url)
            .WhylandMaxLen(Episode.MaxVideoUrlLength)
            .WithName("لینک ویدیو");

        RuleFor(x => x.Url)
            .Must(BeAnAbsoluteHttpUrl)
            .WithMessage("لینک ویدیو باید یک آدرس کامل با http یا https باشد.")
            .When(x => !string.IsNullOrWhiteSpace(x.Url));
    }

    /// <summary>Whether the text is an absolute http(s) URL.</summary>
    /// <param name="url">The url.</param>
    /// <returns>True when the condition holds.</returns>
    private static bool BeAnAbsoluteHttpUrl(string? url)
        => Uri.TryCreate(url?.Trim(), UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}
