using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Contracts.Ascents;
using MediatR;
using SocialService.Application.FeedAscents.ProjectAscentRegistered;
using SocialService.Domain.FeedAscents;
using SocialService.Infrastructure.Persistence;

namespace SocialService.Infrastructure.Messaging.Consumers;

internal sealed class AscentRegisteredConsumer(
    ISender sender,
    SocialDbContext dbContext,
    IDateTimeProvider dateTimeProvider) : IdempotentConsumer<AscentRegistered>(sender, dbContext, dateTimeProvider)
{
    protected override ICommand ToCommand(AscentRegistered message) =>
        new ProjectAscentRegisteredCommand(new FeedAscentRegistration(
            new FeedAscentChange(
                message.AscentId,
                message.UserId,
                message.PeakId,
                message.AscentDate,
                Enum.Parse<FeedVisibility>(message.Visibility),
                Utc(message.OccurredAtUtc))
            {
                CompanionIds = message.CompanionIds
            },
            new FeedPeak(message.PeakId, message.PeakName, message.PeakAltitudeM),
            Utc(message.RegisteredAtUtc ?? message.OccurredAtUtc)));

    protected override string Describe(AscentRegistered message) =>
        $"No se pudo proyectar la ascensión {message.AscentId}";
}
