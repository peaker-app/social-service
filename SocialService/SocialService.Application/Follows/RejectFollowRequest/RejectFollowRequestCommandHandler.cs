using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Users;
using SocialService.Domain.Follows;

namespace SocialService.Application.Follows.RejectFollowRequest;

internal sealed class RejectFollowRequestCommandHandler(
    ActiveAccountGuard accountGuard,
    IFollowRepository followRepository,
    IUnitOfWork unitOfWork) : ICommandHandler<RejectFollowRequestCommand>
{
    public async Task<Result> Handle(RejectFollowRequestCommand command, CancellationToken cancellationToken)
    {
        Result active = await accountGuard.EnsureActiveAsync(command.FolloweeId, cancellationToken);

        if (active.IsFailure)
        {
            return active;
        }

        Follow? request = await followRepository.GetAsync(command.RequesterId, command.FolloweeId, cancellationToken);

        if (request is not { IsPending: true })
        {
            return Result.Failure(FollowErrors.RequestNotFound);
        }

        followRepository.Remove(request);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
