using FluentValidation;

namespace SocialService.Application.Notifications.MarkNotificationsRead;

internal sealed class MarkNotificationsReadCommandValidator : AbstractValidator<MarkNotificationsReadCommand>
{
    public MarkNotificationsReadCommandValidator()
    {
        RuleFor(command => command.RecipientId).NotEmpty();
        RuleFor(command => command.UpTo).NotEmpty().OverridePropertyName("upTo");
    }
}
