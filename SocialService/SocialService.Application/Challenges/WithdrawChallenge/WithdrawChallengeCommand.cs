using Common.Application.Messaging;

namespace SocialService.Application.Challenges.WithdrawChallenge;

public sealed record WithdrawChallengeCommand(Guid ChallengeId) : ICommand;
