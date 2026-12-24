namespace SocialService.Application.Suggestions;

public sealed record SuggestionResponse(Guid UserId, int? PeaksInCommon, bool? SameZone);
