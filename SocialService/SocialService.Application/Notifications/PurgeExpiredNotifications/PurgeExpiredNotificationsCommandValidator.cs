using FluentValidation;

namespace SocialService.Application.Notifications.PurgeExpiredNotifications;

internal sealed class PurgeExpiredNotificationsCommandValidator : AbstractValidator<PurgeExpiredNotificationsCommand>
{
    public PurgeExpiredNotificationsCommandValidator()
    {
        RuleFor(command => command.Purge.ReadBeforeUtc).NotEmpty();
        RuleFor(command => command.Purge.UnreadBeforeUtc).NotEmpty();
        RuleFor(command => command.Purge.ModerationBeforeUtc).NotEmpty();
    }
}
