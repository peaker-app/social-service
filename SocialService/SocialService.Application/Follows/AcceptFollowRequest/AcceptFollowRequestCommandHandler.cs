using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Notifications;
using SocialService.Application.Users;
using SocialService.Domain.Follows;

namespace SocialService.Application.Follows.AcceptFollowRequest;

internal sealed class AcceptFollowRequestCommandHandler(
    ActiveAccountGuard accountGuard,
    IFollowRepository followRepository,
    Notifier notifier,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : ICommandHandler<AcceptFollowRequestCommand>
{
    public async Task<Result> Handle(AcceptFollowRequestCommand command, CancellationToken cancellationToken)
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

        request.Accept(dateTimeProvider.UtcNow);
        await notifier.FollowAcceptedAsync(request, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
