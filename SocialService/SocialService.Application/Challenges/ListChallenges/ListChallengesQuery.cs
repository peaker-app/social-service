using Common.Application.Messaging;

namespace SocialService.Application.Challenges.ListChallenges;

public sealed record ListChallengesQuery(Guid? RequesterId) : IQuery<IReadOnlyList<ChallengeResponse>>;
