namespace SocialService.Domain.Challenges;

public sealed record ChallengeDraft(int Year, int Month, ChallengeGoal Goal, Guid PublishedBy, DateTime PublishedAtUtc);
