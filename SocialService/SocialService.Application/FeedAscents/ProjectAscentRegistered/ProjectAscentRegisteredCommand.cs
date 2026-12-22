using Common.Application.Messaging;
using SocialService.Domain.FeedAscents;

namespace SocialService.Application.FeedAscents.ProjectAscentRegistered;

public sealed record ProjectAscentRegisteredCommand(FeedAscentRegistration Registration) : ICommand;
