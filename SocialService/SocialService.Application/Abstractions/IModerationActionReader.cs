using Common.Application.Pagination;
using SocialService.Application.Moderation.ListModerationActions;

namespace SocialService.Application.Abstractions;

public interface IModerationActionReader
{
    Task<PagedResult<ModerationActionListItemResponse>> ListAsync(PageRequest page, CancellationToken cancellationToken);
}
