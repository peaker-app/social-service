namespace SocialService.Application.Suggestions;

public sealed record DismissedSuggestionResponse(Guid UserId, DateTime DismissedAtUtc);
