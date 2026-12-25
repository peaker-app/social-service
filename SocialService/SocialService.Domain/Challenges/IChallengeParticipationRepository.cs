namespace SocialService.Domain.Challenges;

public interface IChallengeParticipationRepository
{
    Task<ChallengeParticipation?> GetAsync(Guid challengeId, Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<ChallengeParticipation>> ListForUserAsync(Guid userId, CancellationToken cancellationToken);

    void Add(ChallengeParticipation participation);

    void Remove(ChallengeParticipation participation);
}
