namespace SocialService.Application.Challenges;

public sealed record BadgeResponse(ChallengeInfo Challenge, DateTime EarnedAtUtc);

public sealed record ChallengeParticipationExportResponse(ChallengeInfo Challenge, DateOnly JoinedOn);
