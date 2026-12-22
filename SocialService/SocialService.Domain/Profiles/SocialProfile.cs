using Common.Domain.Abstractions;

namespace SocialService.Domain.Profiles;

public sealed class SocialProfile : AggregateRoot
{
    private SocialProfile()
    {
    }

    private SocialProfile(Guid userId, ProfileVisibility visibility, DateTime occurredAtUtc) : base(userId)
    {
        Visibility = visibility;
        LastEventAtUtc = occurredAtUtc;
    }

    public ProfileVisibility Visibility { get; private set; }

    public DateTime LastEventAtUtc { get; private set; }

    public bool IsPublic => Visibility is ProfileVisibility.Public;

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
}
