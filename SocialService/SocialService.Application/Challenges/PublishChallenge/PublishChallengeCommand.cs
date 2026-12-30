using Common.Application.Messaging;

namespace SocialService.Application.Challenges.PublishChallenge;

public sealed record ChallengeGoalInput(string? Kind, int Target, int? MinAltitudeMeters);

public sealed record PublishChallengeCommand(Guid AdminId, int Year, int Month, ChallengeGoalInput Goal) : ICommand<Guid>;
