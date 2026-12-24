using Common.Application.Messaging;

namespace SocialService.Application.Suggestions.DismissSuggestion;

public sealed record DismissSuggestionCommand(Guid UserId, Guid DismissedUserId) : ICommand;
