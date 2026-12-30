using Common.Application.Messaging;

namespace SocialService.Application.Challenges.ListUserBadges;

public sealed record ListUserBadgesQuery(Guid UserId, Guid? RequesterId) : IQuery<IReadOnlyList<BadgeResponse>>;
