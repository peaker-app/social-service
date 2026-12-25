namespace SocialService.Domain.Challenges;

public interface IChallengeBadgeRepository
{
    Task<IReadOnlyList<ChallengeBadge>> ListForUserAsync(Guid userId, CancellationToken cancellationToken);

    void Add(ChallengeBadge badge);

    void Remove(ChallengeBadge badge);
}
