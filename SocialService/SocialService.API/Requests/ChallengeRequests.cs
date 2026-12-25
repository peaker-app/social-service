using SocialService.Application.Challenges.AmendChallenge;
using SocialService.Application.Challenges.PublishChallenge;

namespace SocialService.API.Requests;

public sealed record PublishChallengeRequest(int Year, int Month, string? Kind, int Target, int? MinAltitudeMeters)
{
    public PublishChallengeCommand ToCommand(Guid adminId) =>
        new(adminId, Year, Month, new ChallengeGoalInput(Kind, Target, MinAltitudeMeters));
}

public sealed record AmendChallengeRequest(int Target, int? MinAltitudeMeters)
{
    public AmendChallengeCommand ToCommand(Guid challengeId) => new(challengeId, Target, MinAltitudeMeters);
}
