namespace SocialService.Application.Abstractions;

public sealed record NotificationPageRequest(Guid RecipientId, Guid? Before, int Take);
