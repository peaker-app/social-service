using Common.Application.Messaging;

namespace SocialService.Application.Notifications.MarkNotificationsRead;

public sealed record MarkNotificationsReadCommand(Guid RecipientId, Guid UpTo) : ICommand;
