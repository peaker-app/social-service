using Common.Application.Messaging;
using Common.Application.Pagination;
using Common.Domain.Results;
using SocialService.Application.Abstractions;

namespace SocialService.Application.Blocks.ListBlocks;

internal sealed class ListBlocksQueryHandler(IBlockReader reader)
    : IQueryHandler<ListBlocksQuery, PagedResult<BlockListItemResponse>>
{
    public async Task<Result<PagedResult<BlockListItemResponse>>> Handle(
        ListBlocksQuery query,
        CancellationToken cancellationToken)
    {
        Result page = query.Page.Validate();

        return page.IsFailure
            ? Result.Failure<PagedResult<BlockListItemResponse>>(page.Error)
            : await reader.ListBlocksAsync(query.BlockerId, query.Page, cancellationToken);
    }
}
