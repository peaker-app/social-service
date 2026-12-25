using Common.Application.Pagination;
using SocialService.Application.Blocks.ListBlocks;

namespace SocialService.Application.Abstractions;

public interface IBlockReader
{
    Task<PagedResult<BlockListItemResponse>> ListBlocksAsync(
        Guid blockerId,
        PageRequest page,
        CancellationToken cancellationToken);

    Task<IReadOnlySet<Guid>> ListBlockersAmongAsync(Guid blockedId, IReadOnlyCollection<Guid> candidateIds, CancellationToken cancellationToken);
}
