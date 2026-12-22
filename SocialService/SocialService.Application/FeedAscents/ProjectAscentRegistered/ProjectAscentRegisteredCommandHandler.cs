using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Domain.DeletedUsers;
using SocialService.Domain.FeedAscents;

namespace SocialService.Application.FeedAscents.ProjectAscentRegistered;

internal sealed class ProjectAscentRegisteredCommandHandler(
    IDeletedUserRepository deletedUserRepository,
    IFeedAscentRepository feedAscentRepository,
    IUnitOfWork unitOfWork) : ICommandHandler<ProjectAscentRegisteredCommand>
{
    public async Task<Result> Handle(ProjectAscentRegisteredCommand command, CancellationToken cancellationToken)
    {
        FeedAscentChange change = command.Registration.Change;

        if (await deletedUserRepository.GetByUserIdAsync(change.UserId, cancellationToken) is not null)
        {
            return Result.Success();
        }

        FeedAscent? ascent = await feedAscentRepository.GetAsync(change.AscentId, cancellationToken);

        if (ascent is null)
        {
            feedAscentRepository.Add(FeedAscent.FromRegistration(command.Registration));
        }
        else
        {
            ascent.ApplyRegistration(command.Registration);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
