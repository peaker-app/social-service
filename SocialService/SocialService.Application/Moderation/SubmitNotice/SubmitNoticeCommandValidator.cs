using FluentValidation;
using SocialService.Domain.Moderation;
using SocialService.Domain.Common;

namespace SocialService.Application.Moderation.SubmitNotice;

internal sealed class SubmitNoticeCommandValidator : AbstractValidator<SubmitNoticeCommand>
{
    public const int MaxNameLength = 120;

    public const int MaxEmailLength = 320;

    public const int MaxContentUrlLength = 500;

    public SubmitNoticeCommandValidator()
    {
        RuleFor(command => command.Name).NotEmpty().MaximumLength(MaxNameLength).OverridePropertyName("name");
        RuleFor(command => command.Email)
            .NotEmpty().MaximumLength(MaxEmailLength).EmailAddress().OverridePropertyName("email");
        RuleFor(command => command.ContentUrl)
            .NotEmpty().MaximumLength(MaxContentUrlLength).Must(BeWebAddress)
            .OverridePropertyName("contentUrl")
            .WithMessage("Indica la dirección web del contenido.");
        RuleFor(command => command.Reason)
            .Must(EnumCatalog.IsDefined<ReportReason>)
            .OverridePropertyName("reason")
            .WithMessage("El motivo no está en el catálogo.");
        RuleFor(command => command.Explanation)
            .NotEmpty().MaximumLength(Report.MaxExplanationLength).OverridePropertyName("explanation");
        RuleFor(command => command.GoodFaith)
            .Equal(true)
            .OverridePropertyName("goodFaith")
            .WithMessage("Hay que declarar la buena fe del aviso.");
        RuleFor(command => command.Locale)
            .Must(locale => locale is null || NoticeLocales.Supported.Contains(locale))
            .OverridePropertyName("locale");
    }

    private static bool BeWebAddress(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out Uri? uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
}
