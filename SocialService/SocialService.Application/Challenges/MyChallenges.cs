using SocialService.Domain.Challenges;

namespace SocialService.Application.Challenges;

internal sealed class MyChallenges(
    IChallengeParticipationRepository participationRepository,
    IChallengeBadgeRepository badgeRepository,
    ChallengeProgressCalculator progressCalculator)
{
    public async Task<IReadOnlyDictionary<Guid, MyChallengeResponse>> ForAsync(
        Guid userId,
        IReadOnlyList<Challenge> challenges,
        CancellationToken cancellationToken)
    {
        Dictionary<Guid, ChallengeParticipation> joined = (await participationRepository.ListForUserAsync(userId, cancellationToken))
            .ToDictionary(participation => participation.ChallengeId);
        Dictionary<Guid, DateTime> badges = (await badgeRepository.ListForUserAsync(userId, cancellationToken))
            .ToDictionary(badge => badge.ChallengeId, badge => badge.EarnedAtUtc);
        Dictionary<Guid, MyChallengeResponse> mine = [];

        foreach (Challenge challenge in challenges.Where(challenge => joined.ContainsKey(challenge.Id)))
        {
            ChallengeParticipation participation = joined[challenge.Id];
            IReadOnlyDictionary<Guid, int> progress = await progressCalculator.ProgressAsync(
                challenge, [new ChallengeParticipant(userId, participation.JoinedOn)], cancellationToken);
            mine[challenge.Id] = new MyChallengeResponse(
                participation.JoinedOn,
                progress[userId],
                badges.TryGetValue(challenge.Id, out DateTime earned) ? earned : null);
        }

        return mine;
    }
}
