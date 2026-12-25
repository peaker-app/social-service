using Common.Domain.Abstractions;

namespace SocialService.Domain.Challenges;

public sealed class ChallengeBadge : AggregateRoot
{
    private ChallengeBadge()
    {
    }

    private ChallengeBadge(Guid id, Guid challengeId, Guid userId, DateTime earnedAtUtc) : base(id)
    {
        ChallengeId = challengeId;
        UserId = userId;
        EarnedAtUtc = earnedAtUtc;
    }

    public Guid ChallengeId { get; private set; }

    public Guid UserId { get; private set; }

    public DateTime EarnedAtUtc { get; private set; }

    public static ChallengeBadge Award(Guid challengeId, Guid userId, DateTime earnedAtUtc) =>
        new(Guid.CreateVersion7(), challengeId, userId, earnedAtUtc);
}
