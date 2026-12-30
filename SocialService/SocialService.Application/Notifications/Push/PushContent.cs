using SocialService.Domain.Notifications;

namespace SocialService.Application.Notifications.Push;

public sealed record PushContent(Guid NotificationId, Guid RecipientId, NotificationType Type, string? ActorName, string? SubjectName, string Path);
