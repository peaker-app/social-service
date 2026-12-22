using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Contracts.Peaks;
using MediatR;
using SocialService.Application.FeedAscents.SyncFeedPeak;
using SocialService.Infrastructure.Persistence;

namespace SocialService.Infrastructure.Messaging.Consumers;

internal sealed class PeakUpdatedConsumer(
    ISender sender,
    SocialDbContext dbContext,
    IDateTimeProvider dateTimeProvider) : IdempotentConsumer<PeakUpdated>(sender, dbContext, dateTimeProvider)
{
    protected override ICommand ToCommand(PeakUpdated message) =>
        new SyncFeedPeakCommand(message.PeakId, message.Name, message.AltitudeM);

    protected override string Describe(PeakUpdated message) =>
        $"No se pudo sincronizar el pico {message.PeakId} en el feed";
}
