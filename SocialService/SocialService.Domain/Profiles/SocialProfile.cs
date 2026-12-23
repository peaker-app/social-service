using Common.Domain.Abstractions;
using SocialService.Domain.Moderation;

namespace SocialService.Domain.Profiles;

public sealed class SocialProfile : AggregateRoot, IModeratable
{
    private SocialProfile()
    {
    }

    private SocialProfile(Guid userId, ProfileVisibility visibility, DateTime occurredAtUtc) : base(userId)
    {
        Visibility = visibility;
        LastEventAtUtc = occurredAtUtc;
        ModerationStatus = ProfileModerationStatus.Visible;
    }

    public ProfileVisibility Visibility { get; private set; }

    public DateTime LastEventAtUtc { get; private set; }

    public ProfileModerationStatus ModerationStatus { get; private set; }

    public bool IsPublic => Visibility is ProfileVisibility.Public;

    public bool IsHidden => ModerationStatus is ProfileModerationStatus.Hidden;

    public static SocialProfile Project(Guid userId, ProfileVisibility visibility, DateTime occurredAtUtc) =>
        new(userId, visibility, occurredAtUtc);

    public bool Apply(ProfileVisibility visibility, DateTime occurredAtUtc)
    {
        if (occurredAtUtc < LastEventAtUtc)
        {
            return false;
        }

        bool becomesPublic = !IsPublic && visibility is ProfileVisibility.Public;
        Visibility = visibility;
        LastEventAtUtc = occurredAtUtc;

        return becomesPublic;
    }

    public bool IsVisibleTo(Guid? viewerId) => !IsHidden || viewerId == Id;

    public void Hide() => ModerationStatus = ProfileModerationStatus.Hidden;

    public void Restore() => ModerationStatus = ProfileModerationStatus.Visible;
}
