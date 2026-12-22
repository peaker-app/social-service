using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Domain.DeletedUsers;
using SocialService.Domain.Follows;
using SocialService.Domain.Profiles;

namespace SocialService.Application.Users.DeleteUserSocialData;

internal sealed class DeleteUserSocialDataCommandHandler(
    IDeletedUserRepository deletedUserRepository,
    ISocialProfileRepository profileRepository,
    IFollowRepository followRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : ICommandHandler<DeleteUserSocialDataCommand>
{
    public async Task<Result> Handle(DeleteUserSocialDataCommand command, CancellationToken cancellationToken)
    {
        await MarkDeletedAsync(command.UserId, cancellationToken);
        await RemoveProfileAsync(command.UserId, cancellationToken);
        await RemoveFollowsAsync(command.UserId, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    private async Task MarkDeletedAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (await deletedUserRepository.GetByUserIdAsync(userId, cancellationToken) is null)
        {
            deletedUserRepository.Add(DeletedUser.Project(userId, dateTimeProvider.UtcNow));
        }
    }

    private async Task RemoveProfileAsync(Guid userId, CancellationToken cancellationToken)
    {
        SocialProfile? profile = await profileRepository.GetByUserIdAsync(userId, cancellationToken);

        if (profile is not null)
        {
            profileRepository.Remove(profile);
        }
    }

    private async Task RemoveFollowsAsync(Guid userId, CancellationToken cancellationToken)
    {
        foreach (Follow follow in await followRepository.ListInvolvingAsync(userId, cancellationToken))
        {
            followRepository.Remove(follow);
        }
    }
}
