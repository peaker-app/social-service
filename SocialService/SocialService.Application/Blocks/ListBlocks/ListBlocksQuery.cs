using Common.Application.Messaging;
using Common.Application.Pagination;

namespace SocialService.Application.Blocks.ListBlocks;

public sealed record ListBlocksQuery(Guid BlockerId, PageRequest Page) : IQuery<PagedResult<BlockListItemResponse>>;
