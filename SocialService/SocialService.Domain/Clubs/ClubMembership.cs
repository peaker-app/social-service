using Common.Domain.Abstractions;

namespace SocialService.Domain.Clubs;

public sealed class ClubMembership : Entity
{
    private ClubMembership()
    {
    }

    private ClubMembership(Guid id, Guid clubId, Guid userId) : base(id)
    {
        ClubId = clubId;
        UserId = userId;
    }

    public Guid ClubId { get; private set; }

    public Guid UserId { get; private set; }

    public ClubRole Role { get; private set; }

    public ClubMembershipStatus Status { get; private set; }

    public DateTime? JoinedAtUtc { get; private set; }

    public bool ShowInRanking { get; private set; } = true;

    public bool IsActive => Status is ClubMembershipStatus.Active;

    internal static ClubMembership Owner(Guid clubId, Guid userId, DateTime joinedAtUtc) =>
        Pending(clubId, userId, ClubMembershipStatus.Active, ClubRole.Owner).ActivatedAt(joinedAtUtc);

    internal static ClubMembership Pending(Guid clubId, Guid userId, ClubMembershipStatus status, ClubRole role = ClubRole.Member) =>
        new(Guid.CreateVersion7(), clubId, userId) { Role = role, Status = status };

    internal ClubMembership ActivatedAt(DateTime joinedAtUtc)
    {
        Status = ClubMembershipStatus.Active;
        JoinedAtUtc = joinedAtUtc;

        return this;
    }

    internal void ChangeRole(ClubRole role) => Role = role;

    internal void SetRankingVisibility(bool visible) => ShowInRanking = visible;
}
