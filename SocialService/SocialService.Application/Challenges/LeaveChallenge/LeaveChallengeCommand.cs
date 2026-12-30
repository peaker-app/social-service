using Common.Application.Messaging;

namespace SocialService.Application.Challenges.LeaveChallenge;

public sealed record LeaveChallengeCommand(Guid ChallengeId, Guid UserId) : ICommand;
