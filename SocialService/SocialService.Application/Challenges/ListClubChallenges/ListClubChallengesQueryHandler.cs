using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Abstractions;
using SocialService.Domain.Challenges;
using SocialService.Domain.Clubs;

namespace SocialService.Application.Challenges.ListClubChallenges;

internal sealed class ListClubChallengesQueryHandler(
    IClubRepository clubRepository,
    IChallengeRepository challengeRepository,
    IChallengeReader challengeReader,
    IDateTimeProvider dateTimeProvider) : IQueryHandler<ListClubChallengesQuery, IReadOnlyList<ClubChallengeResponse>>
{
    public async Task<Result<IReadOnlyList<ClubChallengeResponse>>> Handle(
        ListClubChallengesQuery query,
        CancellationToken cancellationToken)
    {
        Club? club = await clubRepository.GetAsync(query.ClubId, cancellationToken);

        if (club is null || !club.IsReadableBy(query.RequesterId))
        {
            return Result.Failure<IReadOnlyList<ClubChallengeResponse>>(ClubErrors.NotFound);
        }

        DateOnly today = DateOnly.FromDateTime(dateTimeProvider.UtcNow);
        DateOnly monthStart = new(today.Year, today.Month, 1);
        IReadOnlyList<Challenge> challenges = await challengeRepository.ListPublishedBetweenAsync(
            monthStart, monthStart.AddMonths(1).AddDays(-1), cancellationToken);
        IReadOnlyDictionary<Guid, ClubChallengeCounts> counts = await challengeReader.CountClubAsync(
            club.Id, [.. challenges.Select(challenge => challenge.Id)], cancellationToken);

        return challenges
            .Select(challenge =>
            {
                ClubChallengeCounts count = counts.GetValueOrDefault(challenge.Id) ?? new ClubChallengeCounts(0, 0);

                return new ClubChallengeResponse(ChallengeInfo.Of(challenge), count.Members, count.Completed);
            })
            .ToList();
    }
}
