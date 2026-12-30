using Common.Domain.Abstractions;
using Common.Domain.Results;

namespace SocialService.Domain.Challenges;

public sealed class ChallengeParticipation : AggregateRoot
{
    private ChallengeParticipation()
    {
    }

    private ChallengeParticipation(Guid id, Guid challengeId, Guid userId, DateTime joinedAtUtc) : base(id)
    {
        ChallengeId = challengeId;
        UserId = userId;
        JoinedAtUtc = joinedAtUtc;
        JoinedOn = DateOnly.FromDateTime(joinedAtUtc);
    }

    public Guid ChallengeId { get; private set; }

    public Guid UserId { get; private set; }

    public DateOnly JoinedOn { get; private set; }

    public DateTime JoinedAtUtc { get; private set; }

    public static Result<ChallengeParticipation> Join(Challenge challenge, Guid userId, DateTime nowUtc) =>
        challenge.AcceptsParticipants(DateOnly.FromDateTime(nowUtc))
            ? new ChallengeParticipation(Guid.CreateVersion7(), challenge.Id, userId, nowUtc)
            : Result.Failure<ChallengeParticipation>(ChallengeErrors.NotFound);
}
