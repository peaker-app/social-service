using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Domain.DeletedUsers;

namespace SocialService.Application.Users.DeleteUserSocialData;

internal sealed class DeleteUserSocialDataCommandHandler(
    IDeletedUserRepository deletedUserRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : ICommandHandler<DeleteUserSocialDataCommand>
{
    public async Task<Result> Handle(DeleteUserSocialDataCommand command, CancellationToken cancellationToken)
    {
        DeletedUser? tombstone = await deletedUserRepository.GetByUserIdAsync(command.UserId, cancellationToken);

        if (tombstone is not null)
        {
            return Result.Success();
        }

        deletedUserRepository.Add(DeletedUser.Project(command.UserId, dateTimeProvider.UtcNow));
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
