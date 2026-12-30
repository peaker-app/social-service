using Common.Application.Abstractions;
using SocialService.Application.Notifications;
using SocialService.Domain.Challenges;

namespace SocialService.Application.Challenges;

internal sealed class ChallengeAwards(
    IChallengeParticipationRepository participationRepository,
    IChallengeRepository challengeRepository,
    IChallengeBadgeRepository badgeRepository,
    ChallengeProgressCalculator progressCalculator,
    Notifier notifier,
    IDateTimeProvider dateTimeProvider)
{
    public async Task<bool> EvaluateAsync(Guid userId, CancellationToken cancellationToken)
    {
        IReadOnlyList<ChallengeParticipation> participations = await participationRepository.ListForUserAsync(userId, cancellationToken);

        if (participations.Count == 0)
        {
            return false;
        }

        HashSet<Guid> earned = [.. (await badgeRepository.ListForUserAsync(userId, cancellationToken)).Select(badge => badge.ChallengeId)];
        List<ChallengeParticipation> pending = [.. participations.Where(participation => !earned.Contains(participation.ChallengeId))];
        Dictionary<Guid, Challenge> challenges = (await challengeRepository.ListAsync(
                [.. pending.Select(participation => participation.ChallengeId)], cancellationToken))
            .ToDictionary(challenge => challenge.Id);

        bool awarded = false;

        foreach (ChallengeParticipation participation in pending)
        {
            if (challenges.TryGetValue(participation.ChallengeId, out Challenge? challenge) && challenge.AwardsOn(Today))
            {
                awarded |= await AwardIfReachedAsync(challenge, participation, cancellationToken);
            }
        }

        return awarded;
    }

    private async Task<bool> AwardIfReachedAsync(Challenge challenge, ChallengeParticipation participation, CancellationToken cancellationToken)
    {
        IReadOnlyDictionary<Guid, int> progress = await progressCalculator.ProgressAsync(
            challenge, [new ChallengeParticipant(participation.UserId, participation.JoinedOn)], cancellationToken);

        if (progress[participation.UserId] < challenge.Target)
        {
            return false;
        }

        badgeRepository.Add(ChallengeBadge.Award(challenge.Id, participation.UserId, dateTimeProvider.UtcNow));
        notifier.ChallengeCompleted(challenge, participation.UserId);

        return true;
    }

    private DateOnly Today => DateOnly.FromDateTime(dateTimeProvider.UtcNow);
}
