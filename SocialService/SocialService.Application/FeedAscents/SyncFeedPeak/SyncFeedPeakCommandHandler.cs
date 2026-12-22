using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Domain.FeedAscents;

namespace SocialService.Application.FeedAscents.SyncFeedPeak;

internal sealed class SyncFeedPeakCommandHandler(
    IFeedAscentRepository feedAscentRepository,
    IUnitOfWork unitOfWork) : ICommandHandler<SyncFeedPeakCommand>
{
    public async Task<Result> Handle(SyncFeedPeakCommand command, CancellationToken cancellationToken)
    {
        IReadOnlyList<FeedAscent> ascents = await feedAscentRepository.ListByPeakAsync(command.PeakId, cancellationToken);

        foreach (FeedAscent ascent in ascents)
        {
            ascent.SyncPeak(command.Name, command.AltitudeMeters);
        }

        if (ascents.Count > 0)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }
}
