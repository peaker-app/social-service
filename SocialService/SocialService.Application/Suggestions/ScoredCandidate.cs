namespace SocialService.Application.Suggestions;

public sealed record ScoredCandidate(Guid UserId, int PeaksInCommon, bool SameZone);
