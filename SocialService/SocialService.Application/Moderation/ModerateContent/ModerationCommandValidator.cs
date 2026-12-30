using FluentValidation;
using SocialService.Domain.Moderation;
using SocialService.Domain.Common;

namespace SocialService.Application.Moderation.ModerateContent;

internal abstract class ModerationCommandValidator<TCommand> : AbstractValidator<TCommand>
    where TCommand : IModerationCommand
{
    protected ModerationCommandValidator()
    {
        RuleFor(command => command.ActorId).NotEmpty();
        RuleFor(command => command.Request.TargetType)
            .Must(EnumCatalog.IsDefined<ModerationTargetType>)
            .OverridePropertyName("targetType")
            .WithMessage("El tipo de contenido no es moderable.");
        RuleFor(command => command.Request.TargetId).NotEmpty().OverridePropertyName("targetId");
        RuleFor(command => command.Request.Reason)
            .Must(EnumCatalog.IsDefined<ReportReason>)
            .OverridePropertyName("reason")
            .WithMessage("El motivo no está en el catálogo.");
        RuleFor(command => command.Request.Statement)
            .NotEmpty()
            .MaximumLength(ModerationAction.MaxStatementLength)
            .OverridePropertyName("statement");
    }
}
