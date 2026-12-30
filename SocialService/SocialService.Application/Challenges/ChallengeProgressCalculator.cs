using SocialService.Application.Abstractions;
using SocialService.Domain.Challenges;

namespace SocialService.Application.Challenges;

internal sealed class ChallengeProgressCalculator(IChallengeAscentReader ascentReader)
{
    public async Task<IReadOnlyDictionary<Guid, int>> ProgressAsync(
        Challenge challenge,
        IReadOnlyCollection<ChallengeParticipant> participants,
        CancellationToken cancellationToken)
    {
        if (participants.Count == 0)
        {
            return new Dictionary<Guid, int>();
        }

        List<Guid> userIds = [.. participants.Select(participant => participant.UserId).Distinct()];
        DateOnly from = challenge.CountsFrom(participants.Min(participant => participant.JoinedOn));
        IReadOnlyList<UserCountedAscent> ascents = await ascentReader.ListCountedAsync(userIds, from, challenge.EndsOn, cancellationToken);
        IReadOnlySet<UserPeak> climbedBefore = await ClimbedBeforeAsync(challenge, userIds, ascents, cancellationToken);
        ILookup<Guid, CountedAscent> byUser = ascents.ToLookup(row => row.UserId, row => row.Ascent);
        ILookup<Guid, Guid> priorPeaks = climbedBefore.ToLookup(peak => peak.UserId, peak => peak.PeakId);

        return participants.ToDictionary(
            participant => participant.UserId,
            participant => challenge.ProgressOf(
                participant.JoinedOn,
                byUser[participant.UserId],
                priorPeaks[participant.UserId].ToHashSet()));
    }

    private async Task<IReadOnlySet<UserPeak>> ClimbedBeforeAsync(
        Challenge challenge,
        IReadOnlyCollection<Guid> userIds,
        IReadOnlyList<UserCountedAscent> ascents,
        CancellationToken cancellationToken)
    {
        if (challenge.Kind is not ChallengeKind.NewPeaks || ascents.Count == 0)
        {
            return new HashSet<UserPeak>();
        }

        List<Guid> peakIds = [.. ascents.Select(row => row.Ascent.PeakId).Distinct()];

        return (await ascentReader.ListClimbedBeforeAsync(userIds, peakIds, challenge.StartsOn, cancellationToken)).ToHashSet();
    }
}
