namespace SocialService.Domain.Suggestions;

public sealed record SuggestionDismissalDraft(Guid UserId, Guid DismissedUserId, DateTime DismissedAtUtc);
