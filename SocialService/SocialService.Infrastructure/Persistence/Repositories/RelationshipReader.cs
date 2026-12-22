using Microsoft.EntityFrameworkCore;
using SocialService.Application.Abstractions;
using SocialService.Application.Follows.GetRelationship;
using SocialService.Domain.Follows;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed class RelationshipReader(SocialDbContext context) : IRelationshipReader
{
    public async Task<IReadOnlyList<RelationshipResponse>> ResolveAsync(
        Guid viewerId,
        IReadOnlyCollection<Guid> ownerIds,
        CancellationToken cancellationToken)
    {
        HashSet<Guid> followed = await FollowedAmongAsync(viewerId, ownerIds, cancellationToken);
        HashSet<Guid> blocked = await BlockedAmongAsync(viewerId, ownerIds, cancellationToken);

        return [.. ownerIds.Select(ownerId => new RelationshipResponse(
            ownerId,
            followed.Contains(ownerId) && !blocked.Contains(ownerId),
            blocked.Contains(ownerId)))];
    }

    private async Task<HashSet<Guid>> FollowedAmongAsync(
        Guid viewerId,
        IReadOnlyCollection<Guid> ownerIds,
        CancellationToken cancellationToken) =>
        [.. await context.Follows.AsNoTracking()
            .Where(follow => follow.FollowerId == viewerId
                && follow.Status == FollowStatus.Accepted
                && ownerIds.Contains(follow.FolloweeId))
            .Select(follow => follow.FolloweeId)
            .ToListAsync(cancellationToken)];

    private async Task<HashSet<Guid>> BlockedAmongAsync(
        Guid viewerId,
        IReadOnlyCollection<Guid> ownerIds,
        CancellationToken cancellationToken) =>
        [.. await context.Blocks.AsNoTracking()
            .Where(block => (block.BlockerId == viewerId && ownerIds.Contains(block.BlockedId))
                || (block.BlockedId == viewerId && ownerIds.Contains(block.BlockerId)))
            .Select(block => block.BlockerId == viewerId ? block.BlockedId : block.BlockerId)
            .ToListAsync(cancellationToken)];
}
