using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Notifications;
using SocialService.Application.Users;
using SocialService.Domain.Blocks;
using SocialService.Domain.Common;
using SocialService.Domain.Follows;
using SocialService.Domain.Profiles;

namespace SocialService.Application.Follows.FollowUser;

internal sealed class FollowUserCommandHandler(
    ActiveAccountGuard accountGuard,
    ISocialProfileRepository profileRepository,
    IBlockRepository blockRepository,
    IFollowRepository followRepository,
    Notifier notifier,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : ICommandHandler<FollowUserCommand, FollowResultResponse>
{
    public async Task<Result<FollowResultResponse>> Handle(FollowUserCommand command, CancellationToken cancellationToken)
    {
        Result<SocialProfile> followee = await ResolveFolloweeAsync(command, cancellationToken);

        if (followee.IsFailure)
        {
            return Result.Failure<FollowResultResponse>(followee.Error);
        }

        Result<Follow> follow = Follow.Request(new FollowDraft(command.FollowerId, followee.Value, dateTimeProvider.UtcNow));

        if (follow.IsFailure)
        {
            return Result.Failure<FollowResultResponse>(follow.Error);
        }

        Result capacity = await EnsureCanRequestAsync(follow.Value, cancellationToken);

        return capacity.IsFailure
            ? Result.Failure<FollowResultResponse>(capacity.Error)
            : await PersistAsync(follow.Value, cancellationToken);
    }

    private async Task<Result<SocialProfile>> ResolveFolloweeAsync(
        FollowUserCommand command,
        CancellationToken cancellationToken)
    {
        Result active = await accountGuard.EnsureActiveAsync(command.FollowerId, cancellationToken);

        if (active.IsFailure)
        {
            return Result.Failure<SocialProfile>(active.Error);
        }

        SocialProfile? followee = await profileRepository.GetByUserIdAsync(command.FolloweeId, cancellationToken);

        return followee is null or { IsHidden: true }
            || await blockRepository.ExistsBetweenAsync(command.FollowerId, command.FolloweeId, cancellationToken)
            ? Result.Failure<SocialProfile>(SocialErrors.UserNotFound)
            : followee;
    }

    private async Task<Result> EnsureCanRequestAsync(Follow follow, CancellationToken cancellationToken)
    {
        if (await followRepository.GetAsync(follow.FollowerId, follow.FolloweeId, cancellationToken) is not null)
        {
            return Result.Failure(FollowErrors.AlreadyExists);
        }

        return follow.IsPending
            && await followRepository.CountPendingSentAsync(follow.FollowerId, cancellationToken) >= Follow.MaxPendingRequestsSent
            ? Result.Failure(FollowErrors.PendingLimitReached)
            : Result.Success();
    }

    private async Task<Result<FollowResultResponse>> PersistAsync(Follow follow, CancellationToken cancellationToken)
    {
        followRepository.Add(follow);
        await notifier.FollowedAsync(follow, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new FollowResultResponse(
            follow.FolloweeId,
            follow.IsAccepted ? FollowResultResponse.Following : FollowResultResponse.Requested);
    }
}
