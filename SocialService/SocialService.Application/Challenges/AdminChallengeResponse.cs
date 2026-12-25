namespace SocialService.Application.Challenges;

public sealed record AdminChallengeResponse(ChallengeInfo Challenge, string Status, int Participants, int Badges);
