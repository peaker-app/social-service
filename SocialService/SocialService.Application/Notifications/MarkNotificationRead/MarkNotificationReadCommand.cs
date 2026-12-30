using Common.Application.Messaging;

namespace SocialService.Application.Notifications.MarkNotificationRead;

public sealed record MarkNotificationReadCommand(Guid RecipientId, Guid NotificationId) : ICommand;
