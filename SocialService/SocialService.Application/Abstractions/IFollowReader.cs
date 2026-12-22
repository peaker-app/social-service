using Common.Application.Pagination;
using SocialService.Application.Follows.ListFollowers;
using SocialService.Application.Users.ExportMySocialData;

namespace SocialService.Application.Abstractions;

public interface IFollowReader
{
    Task<PagedResult<FollowListItemResponse>> ListFollowersAsync(
        Guid userId,
        PageRequest page,
        CancellationToken cancellationToken);

    Task<PagedResult<FollowListItemResponse>> ListFollowingAsync(
        Guid userId,
        PageRequest page,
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

    Task<SocialExportResponse> ExportAsync(Guid userId, CancellationToken cancellationToken);
}
