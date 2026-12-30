namespace SocialService.Infrastructure.Maintenance;

public sealed class DataRetentionOptions
{
    public const string SectionName = "DataRetention";

    public bool Enabled { get; init; } = true;

    public TimeSpan Interval { get; init; } = TimeSpan.FromHours(24);

    public TimeSpan NotifierData { get; init; } = TimeSpan.FromDays(183);

    public TimeSpan ReadNotifications { get; init; } = TimeSpan.FromDays(90);

    public TimeSpan UnreadNotifications { get; init; } = TimeSpan.FromDays(365);

    public TimeSpan ModerationNotifications { get; init; } = TimeSpan.FromDays(730);
}
