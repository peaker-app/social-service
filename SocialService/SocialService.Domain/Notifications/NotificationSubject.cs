namespace SocialService.Domain.Notifications;

public sealed record NotificationSubject(NotificationSubjectType Type, Guid Id);
