namespace SocialService.Domain.Moderation;

public interface IReportRepository
{
    void Add(Report report);

    Task<Report?> GetAsync(Guid reportId, CancellationToken cancellationToken);

    Task<bool> ExistsAsync(Guid reporterId, ModerationTarget target, CancellationToken cancellationToken);

    Task<int> CountFiledSinceAsync(Guid reporterId, DateTime sinceUtc, CancellationToken cancellationToken);

    Task<IReadOnlyList<Report>> ListFiledByAsync(Guid reporterId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Report>> ListNotifierDataResolvedBeforeAsync(DateTime cutoffUtc, CancellationToken cancellationToken);
}
