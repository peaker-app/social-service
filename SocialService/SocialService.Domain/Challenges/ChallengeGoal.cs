namespace SocialService.Domain.Challenges;

public sealed record ChallengeGoal(ChallengeKind Kind, int Target, int? MinAltitudeMeters);
