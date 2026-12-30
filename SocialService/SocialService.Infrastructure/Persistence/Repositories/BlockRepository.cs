using Microsoft.EntityFrameworkCore;
using SocialService.Domain.Blocks;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed class BlockRepository(SocialDbContext context) : IBlockRepository
{
    public Task<Block?> GetAsync(Guid blockerId, Guid blockedId, CancellationToken cancellationToken) =>
        context.Blocks.FirstOrDefaultAsync(
            block => block.BlockerId == blockerId && block.BlockedId == blockedId,
            cancellationToken);

    public Task<bool> ExistsBetweenAsync(Guid firstUserId, Guid secondUserId, CancellationToken cancellationToken) =>
        context.Blocks.AnyAsync(
            block => (block.BlockerId == firstUserId && block.BlockedId == secondUserId)
                || (block.BlockerId == secondUserId && block.BlockedId == firstUserId),
            cancellationToken);

    public Task<bool> AnyBlockedByAsync(IReadOnlyCollection<Guid> blockerIds, Guid blockedId, CancellationToken cancellationToken) =>
        context.Blocks.AnyAsync(block => blockerIds.Contains(block.BlockerId) && block.BlockedId == blockedId, cancellationToken);

    public async Task<IReadOnlyList<Block>> ListInvolvingAsync(Guid userId, CancellationToken cancellationToken) =>
        await context.Blocks
            .Where(block => block.BlockerId == userId || block.BlockedId == userId)
            .ToListAsync(cancellationToken);

    public void Add(Block block) => context.Blocks.Add(block);

    public void Remove(Block block) => context.Blocks.Remove(block);
}
