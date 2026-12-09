namespace Whyland.Application.Features.Media.SupportAttachments.Queries.GetAttachmentDownload;

/// <summary>Validates <see cref="GetSupportAttachmentDownloadQuery"/> before the authorization lookup.</summary>
public sealed class GetSupportAttachmentDownloadQueryValidator : AbstractValidator<GetSupportAttachmentDownloadQuery>
{
    /// <summary>Defines the validation rules for <see cref="GetSupportAttachmentDownloadQuery"/>.</summary>
    public GetSupportAttachmentDownloadQueryValidator()
    {
        RuleFor(x => x.AttachmentId.Value)
            .WhylandGreaterThan(0L)
            .WithName("شناسه پیوست");
    }
}
