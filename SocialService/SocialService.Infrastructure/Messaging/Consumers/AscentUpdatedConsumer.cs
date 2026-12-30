using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Contracts.Ascents;
using MediatR;
using SocialService.Application.FeedAscents.ProjectAscentUpdated;
using SocialService.Domain.FeedAscents;
using SocialService.Infrastructure.Persistence;

namespace SocialService.Infrastructure.Messaging.Consumers;

internal sealed class AscentUpdatedConsumer(
    ISender sender,
    SocialDbContext dbContext,
    IDateTimeProvider dateTimeProvider) : IdempotentConsumer<AscentUpdated>(sender, dbContext, dateTimeProvider)
{
    protected override ICommand ToCommand(AscentUpdated message) =>
        new ProjectAscentUpdatedCommand(new FeedAscentChange(
            message.AscentId,
            message.UserId,
            message.PeakId,
            message.AscentDate,
            Enum.Parse<FeedVisibility>(message.Visibility),
            Utc(message.OccurredAtUtc))
        {
            CompanionIds = message.CompanionIds
        });

    protected override string Describe(AscentUpdated message) =>
        $"No se pudo actualizar la ascensión {message.AscentId} en el feed";
}
