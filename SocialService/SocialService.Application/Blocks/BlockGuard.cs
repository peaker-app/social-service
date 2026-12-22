using SocialService.Domain.Blocks;

namespace SocialService.Application.Blocks;

internal sealed class BlockGuard(IBlockRepository blockRepository)
{
    public async Task<bool> IsBlockedAsync(Guid ownerId, Guid? requesterId, CancellationToken cancellationToken) =>
        requesterId is { } requester
        && requester != ownerId
        && await blockRepository.ExistsBetweenAsync(ownerId, requester, cancellationToken);
}
