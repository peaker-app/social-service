using Common.Domain.Abstractions;
using SocialService.Domain.Moderation;

namespace SocialService.Domain.Profiles;

public sealed class SocialProfile : AggregateRoot, IModeratable
{
    private SocialProfile()
    {
    }

    private SocialProfile(Guid userId, ProfileSnapshot snapshot) : base(userId)
    {
        Visibility = snapshot.Visibility;
        CountryCode = snapshot.CountryCode;
        DisplayName = snapshot.DisplayName;
        LastEventAtUtc = snapshot.OccurredAtUtc;
        ModerationStatus = ProfileModerationStatus.Visible;
    }

    public ProfileVisibility Visibility { get; private set; }

    public string? CountryCode { get; private set; }

    public string? DisplayName { get; private set; }

    public DateTime LastEventAtUtc { get; private set; }

    public ProfileModerationStatus ModerationStatus { get; private set; }

    public bool IsPublic => Visibility is ProfileVisibility.Public;

    public bool IsHidden => ModerationStatus is ProfileModerationStatus.Hidden;

    public static SocialProfile Project(Guid userId, ProfileVisibility visibility, DateTime occurredAtUtc) =>
        Project(userId, new ProfileSnapshot(visibility, null, occurredAtUtc));

    public static SocialProfile Project(Guid userId, ProfileSnapshot snapshot) => new(userId, snapshot);

    public bool Apply(ProfileSnapshot snapshot)
    {
        if (snapshot.OccurredAtUtc < LastEventAtUtc)
        {
            return false;
        }

        bool becomesPublic = !IsPublic && snapshot.Visibility is ProfileVisibility.Public;
        Visibility = snapshot.Visibility;
        CountryCode = snapshot.CountryCode;
        DisplayName = snapshot.DisplayName ?? DisplayName;
        LastEventAtUtc = snapshot.OccurredAtUtc;

        return becomesPublic;
    }

    public bool IsVisibleTo(Guid? viewerId) => !IsHidden || viewerId == Id;

    public void Hide() => ModerationStatus = ProfileModerationStatus.Hidden;

    public void Restore() => ModerationStatus = ProfileModerationStatus.Visible;
}
