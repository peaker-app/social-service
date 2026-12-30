using Microsoft.EntityFrameworkCore;
using SocialService.Domain.Follows;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed class FollowRepository(SocialDbContext context) : IFollowRepository
{
    public Task<Follow?> GetAsync(Guid followerId, Guid followeeId, CancellationToken cancellationToken) =>
        context.Follows.FirstOrDefaultAsync(
            follow => follow.FollowerId == followerId && follow.FolloweeId == followeeId,
            cancellationToken);

    public Task<int> CountPendingSentAsync(Guid followerId, CancellationToken cancellationToken) =>
        context.Follows.CountAsync(
            follow => follow.FollowerId == followerId && follow.Status == FollowStatus.Pending,
            cancellationToken);

    public async Task<IReadOnlyList<Follow>> ListPendingForFolloweeAsync(
        Guid followeeId,
        CancellationToken cancellationToken) =>
        await context.Follows
            .Where(follow => follow.FolloweeId == followeeId && follow.Status == FollowStatus.Pending)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Follow>> ListInvolvingAsync(Guid userId, CancellationToken cancellationToken) =>
        await context.Follows
            .Where(follow => follow.FollowerId == userId || follow.FolloweeId == userId)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Follow>> ListBetweenAsync(
        Guid firstUserId,
        Guid secondUserId,
        CancellationToken cancellationToken) =>
        await context.Follows
            .Where(follow => (follow.FollowerId == firstUserId && follow.FolloweeId == secondUserId)
                || (follow.FollowerId == secondUserId && follow.FolloweeId == firstUserId))
            .ToListAsync(cancellationToken);

    public void Add(Follow follow) => context.Follows.Add(follow);

    public void Remove(Follow follow) => context.Follows.Remove(follow);
}
