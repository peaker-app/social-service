using SocialService.Domain.Challenges;

namespace SocialService.Application.Challenges;

public sealed record ChallengeInfo(
    Guid Id,
    int Year,
    int Month,
    DateOnly StartsOn,
    DateOnly EndsOn,
    string Kind,
    int Target,
    int? MinAltitudeMeters)
{
    public static ChallengeInfo Of(Challenge challenge) =>
        new(
            challenge.Id,
            challenge.Year,
            challenge.Month,
            challenge.StartsOn,
            challenge.EndsOn,
            challenge.Kind.ToString(),
            challenge.Target,
            challenge.MinAltitude);
}
