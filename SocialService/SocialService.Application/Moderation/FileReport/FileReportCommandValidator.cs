using FluentValidation;
using SocialService.Domain.Moderation;
using SocialService.Domain.Common;

namespace SocialService.Application.Moderation.FileReport;

internal sealed class FileReportCommandValidator : AbstractValidator<FileReportCommand>
{
    public FileReportCommandValidator()
    {
        RuleFor(command => command.ReporterId).NotEmpty();
        RuleFor(command => command.Input.TargetType)
            .Must(EnumCatalog.IsDefined<ModerationTargetType>)
            .OverridePropertyName("targetType")
            .WithMessage("El tipo de contenido no es denunciable.");
        RuleFor(command => command.Input.TargetId).NotEmpty().OverridePropertyName("targetId");
        RuleFor(command => command.Input.AscentId)
            .NotEmpty()
            .When(command => command.Input.TargetType == nameof(ModerationTargetType.Photo))
            .OverridePropertyName("ascentId")
            .WithMessage("Para denunciar una foto hay que indicar su ascensión.");
        RuleFor(command => command.Input.Reason)
            .Must(EnumCatalog.IsDefined<ReportReason>)
            .OverridePropertyName("reason")
            .WithMessage("El motivo no está en el catálogo.");
        RuleFor(command => command.Input.Details)
            .MaximumLength(Report.MaxDetailsLength)
            .OverridePropertyName("details");
    }
}
