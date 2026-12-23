using FluentValidation;

namespace SocialService.Application.Moderation.AnonymizeExpiredNotifiers;

internal sealed class AnonymizeExpiredNotifiersCommandValidator : AbstractValidator<AnonymizeExpiredNotifiersCommand>
{
    public AnonymizeExpiredNotifiersCommandValidator() =>
        RuleFor(command => command.ResolvedBeforeUtc).NotEmpty();
}
