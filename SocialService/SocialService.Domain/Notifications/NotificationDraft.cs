namespace SocialService.Domain.Notifications;

public sealed record NotificationDraft(
    Guid RecipientId,
    NotificationType Type,
    Guid ActorId,
    NotificationSubject Subject,
    string Payload);
