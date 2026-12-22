using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Contracts.Peaks;
using MediatR;
using SocialService.Application.FeedAscents.SyncFeedPeak;
using SocialService.Infrastructure.Persistence;

namespace SocialService.Infrastructure.Messaging.Consumers;

internal sealed class PeakRenamedConsumer(
    ISender sender,
    SocialDbContext dbContext,
    IDateTimeProvider dateTimeProvider) : IdempotentConsumer<PeakRenamed>(sender, dbContext, dateTimeProvider)
{
    protected override ICommand ToCommand(PeakRenamed message) =>
        new SyncFeedPeakCommand(message.PeakId, message.Name, message.AltitudeM);

    protected override string Describe(PeakRenamed message) =>
        $"No se pudo sincronizar el pico {message.PeakId} en el feed";
}
