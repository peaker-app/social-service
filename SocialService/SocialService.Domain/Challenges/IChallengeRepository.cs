namespace SocialService.Domain.Challenges;

public interface IChallengeRepository
{
    Task<Challenge?> GetAsync(Guid challengeId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Challenge>> ListAsync(IReadOnlyCollection<Guid> challengeIds, CancellationToken cancellationToken);

    Task<IReadOnlyList<Challenge>> ListPublishedBetweenAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken);

    Task<int> CountPublishedInMonthAsync(int year, int month, CancellationToken cancellationToken);

    void Add(Challenge challenge);
}
