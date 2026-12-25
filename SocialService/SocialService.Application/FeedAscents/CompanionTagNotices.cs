using SocialService.Application.Notifications;
using SocialService.Domain.FeedAscents;

namespace SocialService.Application.FeedAscents;

internal sealed class CompanionTagNotices(Notifier notifier)
{
    public static IReadOnlySet<Guid> NotifiedBefore(FeedAscent? ascent) =>
        ascent is { IsListable: true } ? ascent.CompanionIds.ToHashSet() : new HashSet<Guid>();

    public async Task NotifyNewcomersAsync(FeedAscent ascent, IReadOnlySet<Guid> notifiedBefore, CancellationToken cancellationToken)
    {
        if (!ascent.IsListable || ascent.Visibility is FeedVisibility.Private)
        {
            return;
        }

        foreach (Guid companionId in ascent.CompanionIds.Where(id => !notifiedBefore.Contains(id)))
        {
            await notifier.CompanionTaggedAsync(ascent, companionId, cancellationToken);
        }
    }
}
