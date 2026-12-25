using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Challenges;
using SocialService.Domain.DeletedUsers;
using SocialService.Domain.FeedAscents;

namespace SocialService.Application.FeedAscents.ProjectAscentRegistered;

internal sealed class ProjectAscentRegisteredCommandHandler(
    IDeletedUserRepository deletedUserRepository,
    IFeedAscentRepository feedAscentRepository,
    CompanionTagNotices companionTagNotices,
    ChallengeAwards challengeAwards,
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
        IReadOnlySet<Guid> notifiedBefore = CompanionTagNotices.NotifiedBefore(ascent);

        if (ascent is null)
        {
            ascent = FeedAscent.FromRegistration(command.Registration);
            feedAscentRepository.Add(ascent);
        }
        else
        {
            ascent.ApplyRegistration(command.Registration);
        }

        await companionTagNotices.NotifyNewcomersAsync(ascent, notifiedBefore, cancellationToken);
        await SaveAndAwardAsync(change.UserId, cancellationToken);

        return Result.Success();
    }

    private async Task SaveAndAwardAsync(Guid userId, CancellationToken cancellationToken)
    {
        await unitOfWork.SaveChangesAsync(cancellationToken);

        if (await challengeAwards.EvaluateAsync(userId, cancellationToken))
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
