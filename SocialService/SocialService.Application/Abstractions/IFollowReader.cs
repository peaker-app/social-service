using Common.Application.Pagination;
using SocialService.Application.Follows.ListFollowers;

namespace SocialService.Application.Abstractions;

public interface IFollowReader
{
    Task<PagedResult<FollowListItemResponse>> ListFollowersAsync(
        FollowListRequest request,
        CancellationToken cancellationToken);

    Task<PagedResult<FollowListItemResponse>> ListFollowingAsync(
        FollowListRequest request,
        CancellationToken cancellationToken);

    Task<PagedResult<FollowListItemResponse>> ListIncomingRequestsAsync(
        Guid userId,
        PageRequest page,
        CancellationToken cancellationToken);

    Task<PagedResult<FollowListItemResponse>> ListSentRequestsAsync(
        Guid userId,
        PageRequest page,
        CancellationToken cancellationToken);

    Task<FollowCounts> CountAsync(Guid userId, CancellationToken cancellationToken);

    Task<FollowExport> ExportAsync(Guid userId, CancellationToken cancellationToken);
}
