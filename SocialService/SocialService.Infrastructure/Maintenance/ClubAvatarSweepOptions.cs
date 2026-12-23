namespace SocialService.Infrastructure.Maintenance;

public sealed class ClubAvatarSweepOptions
{
    public const string SectionName = "ClubAvatarSweep";

    public bool Enabled { get; init; } = true;

    public TimeSpan Interval { get; init; } = TimeSpan.FromHours(24);

    public TimeSpan Retention { get; init; } = TimeSpan.FromHours(24);
}
