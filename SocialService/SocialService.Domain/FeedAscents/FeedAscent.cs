using Common.Domain.Abstractions;
using SocialService.Domain.Moderation;

namespace SocialService.Domain.FeedAscents;

public sealed class FeedAscent : AggregateRoot, IModeratable
{
    private FeedAscent()
    {
    }

    private FeedAscent(Guid ascentId, Guid userId, DateTime lastEventAtUtc) : base(ascentId)
    {
        UserId = userId;
        LastEventAtUtc = lastEventAtUtc;
        ModerationStatus = FeedModerationStatus.Visible;
    }

    public Guid UserId { get; private set; }

    public Guid PeakId { get; private set; }

    public string? PeakName { get; private set; }

    public int? PeakAltitudeMeters { get; private set; }

    public DateOnly AscentDate { get; private set; }

    public FeedVisibility Visibility { get; private set; }

    public FeedModerationStatus ModerationStatus { get; private set; }

    public DateTime? RegisteredAtUtc { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTime LastEventAtUtc { get; private set; }

    public bool IsListable =>
        !IsDeleted && RegisteredAtUtc is not null && PeakName is not null
        && ModerationStatus is FeedModerationStatus.Visible;

    public static FeedAscent FromRegistration(FeedAscentRegistration registration)
    {
        FeedAscent ascent = FromChange(registration.Change);
        ascent.Complete(registration);

        return ascent;
    }

    public static FeedAscent FromChange(FeedAscentChange change)
    {
        FeedAscent ascent = new(change.AscentId, change.UserId, change.OccurredAtUtc);
        ascent.Overwrite(change);

        return ascent;
    }

    public static FeedAscent Tombstone(Guid ascentId, Guid userId, DateTime occurredAtUtc) =>
        new(ascentId, userId, occurredAtUtc) { IsDeleted = true };

    public void ApplyRegistration(FeedAscentRegistration registration)
    {
        if (IsDeleted)
        {
            return;
        }

        bool isNewer = registration.Change.OccurredAtUtc >= LastEventAtUtc;
        RegisteredAtUtc ??= registration.RegisteredAtUtc;

        if (isNewer || PeakName is null)
        {
            SyncPeak(registration.Peak.Name, registration.Peak.AltitudeMeters);
        }

        ApplyChange(registration.Change);
    }

    public void ApplyChange(FeedAscentChange change)
    {
        if (IsDeleted || change.OccurredAtUtc < LastEventAtUtc)
        {
            return;
        }

        Overwrite(change);
        LastEventAtUtc = change.OccurredAtUtc;
    }

    public void ApplyDeletion(DateTime occurredAtUtc)
    {
        IsDeleted = true;
        LastEventAtUtc = occurredAtUtc > LastEventAtUtc ? occurredAtUtc : LastEventAtUtc;
    }

    public void SyncPeak(string name, int altitudeMeters)
    {
        PeakName = name;
        PeakAltitudeMeters = altitudeMeters;
    }

    public void MarkDeleted() => IsDeleted = true;

    public void Hide() => ModerationStatus = FeedModerationStatus.Hidden;

    public void Restore() => ModerationStatus = FeedModerationStatus.Visible;

    public bool RequiresPublicProfileFor(FeedAudience audience) =>
        audience is FeedAudience.Stranger && Visibility is FeedVisibility.Public;

    public bool IsVisibleTo(FeedAudience audience, bool ownerProfileIsPublic) => IsListable && audience switch
    {
        FeedAudience.Owner => true,
        FeedAudience.Follower => Visibility is not FeedVisibility.Private,
        FeedAudience.Stranger => Visibility is FeedVisibility.Public && ownerProfileIsPublic,
        _ => false
    };

    private void Complete(FeedAscentRegistration registration)
    {
        RegisteredAtUtc = registration.RegisteredAtUtc;
        SyncPeak(registration.Peak.Name, registration.Peak.AltitudeMeters);
    }

    private void Overwrite(FeedAscentChange change)
    {
        PeakId = change.PeakId;
        AscentDate = change.AscentDate;
        Visibility = change.Visibility;
    }
}
