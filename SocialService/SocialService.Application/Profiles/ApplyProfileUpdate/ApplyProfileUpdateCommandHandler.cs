using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Domain.DeletedUsers;
using SocialService.Domain.Follows;
using SocialService.Domain.Profiles;

namespace SocialService.Application.Profiles.ApplyProfileUpdate;

internal sealed class ApplyProfileUpdateCommandHandler(
    IDeletedUserRepository deletedUserRepository,
    ISocialProfileRepository profileRepository,
    IFollowRepository followRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : ICommandHandler<ApplyProfileUpdateCommand>
{
    public async Task<Result> Handle(ApplyProfileUpdateCommand command, CancellationToken cancellationToken)
    {
        if (await deletedUserRepository.GetByUserIdAsync(command.UserId, cancellationToken) is not null)
        {
            return Result.Success();
        }

        SocialProfile? profile = await profileRepository.GetByUserIdAsync(command.UserId, cancellationToken);

        if (profile is null)
        {
            profileRepository.Add(SocialProfile.Project(command.UserId, command.Visibility, command.OccurredAtUtc));
        }
        else if (profile.Apply(command.Visibility, command.OccurredAtUtc))
        {
            await AcceptPendingRequestsAsync(command.UserId, cancellationToken);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    private async Task AcceptPendingRequestsAsync(Guid followeeId, CancellationToken cancellationToken)
    {
        IReadOnlyList<Follow> pending = await followRepository.ListPendingForFolloweeAsync(followeeId, cancellationToken);
        DateTime acceptedAtUtc = dateTimeProvider.UtcNow;

        foreach (Follow request in pending)
        {
            request.Accept(acceptedAtUtc);
        }
    }
}
