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
        IReadOnlyList<BlockPair> blocks = await BlocksAmongAsync(viewerId, ownerIds, cancellationToken);
        HashSet<Guid> blocked = [.. blocks.Select(pair => pair.OtherId)];
        HashSet<Guid> blockedByViewer = [.. blocks.Where(pair => pair.ByViewer).Select(pair => pair.OtherId)];

        return [.. ownerIds.Select(ownerId => new RelationshipResponse(
            ownerId,
            followed.Contains(ownerId) && !blocked.Contains(ownerId),
            blocked.Contains(ownerId),
            blockedByViewer.Contains(ownerId)))];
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

    private async Task<IReadOnlyList<BlockPair>> BlocksAmongAsync(
        Guid viewerId,
        IReadOnlyCollection<Guid> ownerIds,
        CancellationToken cancellationToken) =>
        await context.Blocks.AsNoTracking()
            .Where(block => (block.BlockerId == viewerId && ownerIds.Contains(block.BlockedId))
                || (block.BlockedId == viewerId && ownerIds.Contains(block.BlockerId)))
            .Select(block => new BlockPair(
                block.BlockerId == viewerId ? block.BlockedId : block.BlockerId,
                block.BlockerId == viewerId))
            .ToListAsync(cancellationToken);

    private sealed record BlockPair(Guid OtherId, bool ByViewer);
}
