using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Domain.Comments;
using SocialService.Domain.FeedAscents;
using SocialService.Domain.Kudos;

namespace SocialService.Application.FeedAscents.ProjectAscentDeleted;

internal sealed class ProjectAscentDeletedCommandHandler(
    IFeedAscentRepository feedAscentRepository,
    IKudoRepository kudoRepository,
    ICommentRepository commentRepository,
    IUnitOfWork unitOfWork) : ICommandHandler<ProjectAscentDeletedCommand>
{
    public async Task<Result> Handle(ProjectAscentDeletedCommand command, CancellationToken cancellationToken)
    {
        FeedAscent? ascent = await feedAscentRepository.GetAsync(command.AscentId, cancellationToken);

        if (ascent is null)
        {
            feedAscentRepository.Add(FeedAscent.Tombstone(command.AscentId, command.UserId, command.OccurredAtUtc));
        }
        else
        {
            ascent.ApplyDeletion(command.OccurredAtUtc);
        }

        foreach (Kudo kudo in await kudoRepository.ListForAscentAsync(command.AscentId, cancellationToken))
        {
            kudoRepository.Remove(kudo);
        }

        foreach (Comment comment in await commentRepository.ListForAscentAsync(command.AscentId, cancellationToken))
        {
            commentRepository.Remove(comment);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
