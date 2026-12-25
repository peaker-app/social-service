using Microsoft.EntityFrameworkCore;
using SocialService.Domain.Challenges;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed class ChallengeBadgeRepository(SocialDbContext context) : IChallengeBadgeRepository
{
    public async Task<IReadOnlyList<ChallengeBadge>> ListForUserAsync(Guid userId, CancellationToken cancellationToken) =>
        await context.ChallengeBadges.Where(badge => badge.UserId == userId).ToListAsync(cancellationToken);

    public void Add(ChallengeBadge badge) => context.ChallengeBadges.Add(badge);

    public void Remove(ChallengeBadge badge) => context.ChallengeBadges.Remove(badge);
}
