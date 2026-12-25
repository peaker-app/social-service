using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Abstractions;
using SocialService.Domain.Challenges;

namespace SocialService.Application.Challenges.ListChallenges;

internal sealed class ListChallengesQueryHandler(
    IChallengeRepository challengeRepository,
    IChallengeReader challengeReader,
    MyChallenges myChallenges,
    IDateTimeProvider dateTimeProvider) : IQueryHandler<ListChallengesQuery, IReadOnlyList<ChallengeResponse>>
{
    public async Task<Result<IReadOnlyList<ChallengeResponse>>> Handle(ListChallengesQuery query, CancellationToken cancellationToken)
    {
        DateOnly today = DateOnly.FromDateTime(dateTimeProvider.UtcNow);
        DateOnly monthStart = new(today.Year, today.Month, 1);
        IReadOnlyList<Challenge> challenges = await challengeRepository.ListPublishedBetweenAsync(
            monthStart, monthStart.AddMonths(2).AddDays(-1), cancellationToken);
        IReadOnlyDictionary<Guid, int> participants = await challengeReader.CountParticipantsAsync(
            [.. challenges.Select(challenge => challenge.Id)], cancellationToken);
        IReadOnlyDictionary<Guid, MyChallengeResponse> mine = query.RequesterId is Guid requester
            ? await myChallenges.ForAsync(requester, challenges, cancellationToken)
            : new Dictionary<Guid, MyChallengeResponse>();

        return challenges
            .Select(challenge => new ChallengeResponse(
                ChallengeInfo.Of(challenge),
                participants.GetValueOrDefault(challenge.Id),
                mine.GetValueOrDefault(challenge.Id)))
            .ToList();
    }
}
