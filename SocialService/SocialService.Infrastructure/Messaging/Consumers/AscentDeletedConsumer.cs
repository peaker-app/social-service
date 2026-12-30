using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Contracts.Ascents;
using MediatR;
using SocialService.Application.FeedAscents.ProjectAscentDeleted;
using SocialService.Infrastructure.Persistence;

namespace SocialService.Infrastructure.Messaging.Consumers;

internal sealed class AscentDeletedConsumer(
    ISender sender,
    SocialDbContext dbContext,
    IDateTimeProvider dateTimeProvider) : IdempotentConsumer<AscentDeleted>(sender, dbContext, dateTimeProvider)
{
    protected override ICommand ToCommand(AscentDeleted message) =>
        new ProjectAscentDeletedCommand(message.AscentId, message.UserId, Utc(message.OccurredAtUtc));

    protected override string Describe(AscentDeleted message) =>
        $"No se pudo retirar la ascensión {message.AscentId} del feed";
}
