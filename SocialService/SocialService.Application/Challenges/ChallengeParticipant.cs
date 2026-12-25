namespace SocialService.Application.Challenges;

public sealed record ChallengeParticipant(Guid UserId, DateOnly JoinedOn);
