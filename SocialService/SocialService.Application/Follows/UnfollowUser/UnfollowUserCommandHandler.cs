using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Users;
using SocialService.Domain.Follows;

namespace SocialService.Application.Follows.UnfollowUser;

internal sealed class UnfollowUserCommandHandler(
    ActiveAccountGuard accountGuard,
    IFollowRepository followRepository,
    IUnitOfWork unitOfWork) : ICommandHandler<UnfollowUserCommand>
{
    public async Task<Result> Handle(UnfollowUserCommand command, CancellationToken cancellationToken)
    {
        Result active = await accountGuard.EnsureActiveAsync(command.FollowerId, cancellationToken);

        if (active.IsFailure)
        {
            return active;
        }

        Follow? follow = await followRepository.GetAsync(command.FollowerId, command.FolloweeId, cancellationToken);

        if (follow is null)
        {
            return Result.Failure(FollowErrors.NotFound);
        }

        followRepository.Remove(follow);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
