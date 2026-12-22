using Common.Application.Pagination;
using Microsoft.EntityFrameworkCore;
using SocialService.Application.Abstractions;
using SocialService.Application.Blocks.ListBlocks;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed class BlockReader(SocialDbContext context) : IBlockReader
{
    public async Task<PagedResult<BlockListItemResponse>> ListBlocksAsync(
        Guid blockerId,
        PageRequest page,
        CancellationToken cancellationToken)
    {
        IQueryable<BlockListItemResponse> ordered = context.Blocks.AsNoTracking()
            .Where(block => block.BlockerId == blockerId)
            .OrderByDescending(block => block.BlockedAtUtc)
            .ThenByDescending(block => block.Id)
            .Select(block => new BlockListItemResponse(block.BlockedId, block.BlockedAtUtc));

        int totalCount = await ordered.CountAsync(cancellationToken);
        List<BlockListItemResponse> items = await ordered.Skip(page.Skip).Take(page.Size).ToListAsync(cancellationToken);

        return new PagedResult<BlockListItemResponse>(items, page.Page, page.Size, totalCount);
    }
}
