namespace SocialService.Application.Challenges;

public sealed record ClubChallengeResponse(ChallengeInfo Challenge, int Members, int Completed);

public sealed record ClubChallengeMemberResponse(Guid? UserId, int Progress, DateTime? BadgeEarnedAtUtc);
