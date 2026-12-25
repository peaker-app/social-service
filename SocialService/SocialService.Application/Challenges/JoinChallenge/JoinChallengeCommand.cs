using Common.Application.Messaging;

namespace SocialService.Application.Challenges.JoinChallenge;

public sealed record JoinChallengeCommand(Guid ChallengeId, Guid UserId) : ICommand;
