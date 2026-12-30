using FluentValidation;

namespace SocialService.Application.Notifications.MarkNotificationRead;

internal sealed class MarkNotificationReadCommandValidator : AbstractValidator<MarkNotificationReadCommand>
{
    public MarkNotificationReadCommandValidator()
    {
        RuleFor(command => command.RecipientId).NotEmpty();
        RuleFor(command => command.NotificationId).NotEmpty();
    }
}
