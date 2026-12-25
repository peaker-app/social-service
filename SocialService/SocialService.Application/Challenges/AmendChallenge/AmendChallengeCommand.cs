using Common.Application.Messaging;

namespace SocialService.Application.Challenges.AmendChallenge;

public sealed record AmendChallengeCommand(Guid ChallengeId, int Target, int? MinAltitudeMeters) : ICommand;
