using Common.Application.Messaging;
using SocialService.Domain.FeedAscents;

namespace SocialService.Application.FeedAscents.ProjectAscentUpdated;

public sealed record ProjectAscentUpdatedCommand(FeedAscentChange Change) : ICommand;
