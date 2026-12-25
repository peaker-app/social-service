using SocialService.Domain.Challenges;

namespace SocialService.Application.Abstractions;

public sealed record UserCountedAscent(Guid UserId, CountedAscent Ascent);

public sealed record UserPeak(Guid UserId, Guid PeakId);

public interface IChallengeAscentReader
{
    Task<IReadOnlyList<UserCountedAscent>> ListCountedAsync(
        IReadOnlyCollection<Guid> userIds,
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<UserPeak>> ListClimbedBeforeAsync(
        IReadOnlyCollection<Guid> userIds,
        IReadOnlyCollection<Guid> peakIds,
        DateOnly before,
        CancellationToken cancellationToken);
}
