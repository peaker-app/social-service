using Common.Application.Messaging;

namespace SocialService.Application.FeedAscents.SyncFeedPeak;

public sealed record SyncFeedPeakCommand(Guid PeakId, string Name, int AltitudeMeters) : ICommand;
