using Common.Contracts.Ascents;
using Common.Contracts.Peaks;
using Common.Contracts.Profiles;

namespace SocialService.IntegrationTests;

internal static class FeedEvents
{
    public static AscentRegistered Registered(
        Guid ascentId,
        Guid userId,
        string visibility,
        DateTime at,
        DateTime? registeredAt = null,
        Guid? peakId = null) => new()
    {
        MessageId = Guid.CreateVersion7(),
        OccurredAtUtc = at,
        AscentId = ascentId,
        UserId = userId,
        PeakId = peakId ?? PeakId,
        PeakName = "Aneto",
        PeakAltitudeM = 3404,
        AscentDate = new DateOnly(2026, 7, 1),
        Visibility = visibility,
        RegisteredAtUtc = registeredAt ?? at
    };

    public static AscentUpdated Updated(Guid ascentId, Guid userId, string visibility, DateTime at) => new()
    {
        MessageId = Guid.CreateVersion7(),
        OccurredAtUtc = at,
        AscentId = ascentId,
        UserId = userId,
        PeakId = PeakId,
        AscentDate = new DateOnly(2026, 7, 1),
        Visibility = visibility
    };

    public static AscentDeleted Deleted(Guid ascentId, Guid userId, DateTime at) => new()
    {
        MessageId = Guid.CreateVersion7(),
        OccurredAtUtc = at,
        AscentId = ascentId,
        UserId = userId,
        PeakId = PeakId,
        AscentDate = new DateOnly(2026, 7, 1)
    };

    public static PeakRenamed Renamed(Guid peakId, string name) => new()
    {
        MessageId = Guid.CreateVersion7(),
        OccurredAtUtc = DateTime.UtcNow,
        PeakId = peakId,
        Name = name,
        AltitudeM = 3404
    };

    public static ProfileUpdated ProfileBecomes(Guid userId, string visibility) => new()
    {
        MessageId = Guid.CreateVersion7(),
        OccurredAtUtc = DateTime.UtcNow,
        ProfileId = Guid.CreateVersion7(),
        UserId = userId,
        DisplayName = "Montañero",
        Slug = "montanero",
        Visibility = visibility
    };

    public static readonly Guid PeakId = Guid.Parse("0198f000-0000-7000-8000-0000000000aa");
}
