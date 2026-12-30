using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Challenges;
using SocialService.Domain.DeletedUsers;
using SocialService.Domain.FeedAscents;

namespace SocialService.Application.FeedAscents.ProjectAscentUpdated;

internal sealed class ProjectAscentUpdatedCommandHandler(
    IDeletedUserRepository deletedUserRepository,
    IFeedAscentRepository feedAscentRepository,
    CompanionTagNotices companionTagNotices,
    ChallengeAwards challengeAwards,
    IUnitOfWork unitOfWork) : ICommandHandler<ProjectAscentUpdatedCommand>
{
    public async Task<Result> Handle(ProjectAscentUpdatedCommand command, CancellationToken cancellationToken)
    {
        if (await deletedUserRepository.GetByUserIdAsync(command.Change.UserId, cancellationToken) is not null)
        {
            return Result.Success();
        }

        FeedAscent? ascent = await feedAscentRepository.GetAsync(command.Change.AscentId, cancellationToken);
        IReadOnlySet<Guid> notifiedBefore = CompanionTagNotices.NotifiedBefore(ascent);

        if (ascent is null)
        {
            ascent = FeedAscent.FromChange(command.Change);
            feedAscentRepository.Add(ascent);
        }
        else
        {
            ascent.ApplyChange(command.Change);
        }

        await companionTagNotices.NotifyNewcomersAsync(ascent, notifiedBefore, cancellationToken);
        await SaveAndAwardAsync(command.Change.UserId, cancellationToken);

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
