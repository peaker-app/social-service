using SocialService.Domain.Moderation;

namespace SocialService.Application.Moderation.ModerateContent;

internal sealed record ModerationOrder(ModerationActionType Action, ModerationRequest Request, Guid ActorId);
