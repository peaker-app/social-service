using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Users;
using SocialService.Domain.Follows;

namespace SocialService.Application.Follows.RemoveFollower;

internal sealed class RemoveFollowerCommandHandler(
    ActiveAccountGuard accountGuard,
    IFollowRepository followRepository,
    IUnitOfWork unitOfWork) : ICommandHandler<RemoveFollowerCommand>
{
    public async Task<Result> Handle(RemoveFollowerCommand command, CancellationToken cancellationToken)
    {
        Result active = await accountGuard.EnsureActiveAsync(command.FolloweeId, cancellationToken);

        if (active.IsFailure)
        {
            return active;
        }

        Follow? follow = await followRepository.GetAsync(command.FollowerId, command.FolloweeId, cancellationToken);

        if (follow is not { IsAccepted: true })
        {
            return Result.Failure(FollowErrors.NotFound);
        }

        followRepository.Remove(follow);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
