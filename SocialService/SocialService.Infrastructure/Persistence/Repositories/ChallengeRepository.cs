using Microsoft.EntityFrameworkCore;
using SocialService.Domain.Challenges;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed class ChallengeRepository(SocialDbContext context) : IChallengeRepository
{
    public Task<Challenge?> GetAsync(Guid challengeId, CancellationToken cancellationToken) =>
        context.Challenges.FirstOrDefaultAsync(challenge => challenge.Id == challengeId, cancellationToken);

    public async Task<IReadOnlyList<Challenge>> ListAsync(IReadOnlyCollection<Guid> challengeIds, CancellationToken cancellationToken) =>
        challengeIds.Count == 0
            ? []
            : await context.Challenges.Where(challenge => challengeIds.Contains(challenge.Id)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Challenge>> ListPublishedBetweenAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken) =>
        await context.Challenges
            .Where(challenge => challenge.Status == ChallengeStatus.Published && challenge.StartsOn >= from && challenge.StartsOn <= to)
            .OrderBy(challenge => challenge.StartsOn)
            .ThenBy(challenge => challenge.Kind)
            .ThenBy(challenge => challenge.Target)
            .ThenBy(challenge => challenge.Id)
            .ToListAsync(cancellationToken);

    public Task<int> CountPublishedInMonthAsync(int year, int month, CancellationToken cancellationToken) =>
        context.Challenges.CountAsync(
            challenge => challenge.Year == year && challenge.Month == month && challenge.Status == ChallengeStatus.Published,
            cancellationToken);

    public void Add(Challenge challenge) => context.Challenges.Add(challenge);
}
