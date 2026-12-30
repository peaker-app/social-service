namespace SocialService.Application.Challenges;

public sealed record ChallengeResponse(ChallengeInfo Challenge, int Participants, MyChallengeResponse? Me);

public sealed record MyChallengeResponse(DateOnly JoinedOn, int Progress, DateTime? BadgeEarnedAtUtc);
