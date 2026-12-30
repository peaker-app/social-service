using Common.Application.Messaging;

namespace SocialService.Application.FeedAscents.ProjectAscentDeleted;

public sealed record ProjectAscentDeletedCommand(Guid AscentId, Guid UserId, DateTime OccurredAtUtc) : ICommand;
