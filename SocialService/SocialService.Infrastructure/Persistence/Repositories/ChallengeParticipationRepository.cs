using Microsoft.EntityFrameworkCore;
using SocialService.Domain.Challenges;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed class ChallengeParticipationRepository(SocialDbContext context) : IChallengeParticipationRepository
{
    public Task<ChallengeParticipation?> GetAsync(Guid challengeId, Guid userId, CancellationToken cancellationToken) =>
        context.ChallengeParticipations.FirstOrDefaultAsync(
            participation => participation.ChallengeId == challengeId && participation.UserId == userId,
            cancellationToken);

    public async Task<IReadOnlyList<ChallengeParticipation>> ListForUserAsync(Guid userId, CancellationToken cancellationToken) =>
        await context.ChallengeParticipations.Where(participation => participation.UserId == userId).ToListAsync(cancellationToken);

    public void Add(ChallengeParticipation participation) => context.ChallengeParticipations.Add(participation);

    public void Remove(ChallengeParticipation participation) => context.ChallengeParticipations.Remove(participation);
}
