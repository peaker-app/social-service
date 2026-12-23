using Common.Domain.Results;
using SocialService.Application.Blocks;
using SocialService.Domain.Common;
using SocialService.Domain.Follows;
using SocialService.Domain.Profiles;

namespace SocialService.Application.Follows;

internal sealed class FollowListAccess(
    ISocialProfileRepository profileRepository,
    IFollowRepository followRepository,
    BlockGuard blockGuard)
{
    public async Task<Result> EnsureCanListAsync(Guid ownerId, Guid? requesterId, CancellationToken cancellationToken)
    {
        SocialProfile? owner = await profileRepository.GetByUserIdAsync(ownerId, cancellationToken);

        if (owner is null || !owner.IsVisibleTo(requesterId) || await blockGuard.IsBlockedAsync(ownerId, requesterId, cancellationToken))
        {
            return Result.Failure(SocialErrors.UserNotFound);
        }

        return owner.IsPublic || requesterId == ownerId || await FollowsAsync(requesterId, ownerId, cancellationToken)
            ? Result.Success()
            : Result.Failure(SocialErrors.UserNotFound);
    }

    private async Task<bool> FollowsAsync(Guid? requesterId, Guid ownerId, CancellationToken cancellationToken)
    {
        if (requesterId is null)
        {
            return false;
        }

        Follow? follow = await followRepository.GetAsync(requesterId.Value, ownerId, cancellationToken);

        return follow is { IsAccepted: true };
    }
}
