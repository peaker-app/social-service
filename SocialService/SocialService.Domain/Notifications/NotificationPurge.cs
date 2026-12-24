namespace SocialService.Domain.Notifications;

public sealed record NotificationPurge(DateTime ReadBeforeUtc, DateTime UnreadBeforeUtc, DateTime ModerationBeforeUtc);
