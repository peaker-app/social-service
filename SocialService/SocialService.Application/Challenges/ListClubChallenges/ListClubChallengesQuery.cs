using Common.Application.Messaging;

namespace SocialService.Application.Challenges.ListClubChallenges;

public sealed record ListClubChallengesQuery(Guid ClubId, Guid? RequesterId) : IQuery<IReadOnlyList<ClubChallengeResponse>>;
