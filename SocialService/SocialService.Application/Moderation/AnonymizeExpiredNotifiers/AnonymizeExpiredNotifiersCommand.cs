using Common.Application.Messaging;

namespace SocialService.Application.Moderation.AnonymizeExpiredNotifiers;

public sealed record AnonymizeExpiredNotifiersCommand(DateTime ResolvedBeforeUtc) : ICommand<int>;
