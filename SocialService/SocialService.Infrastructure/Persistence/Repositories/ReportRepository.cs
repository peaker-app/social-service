using Microsoft.EntityFrameworkCore;
using SocialService.Domain.Moderation;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed class ReportRepository(SocialDbContext context) : IReportRepository
{
    public void Add(Report report) => context.Reports.Add(report);

    public Task<Report?> GetAsync(Guid reportId, CancellationToken cancellationToken) =>
        context.Reports.FirstOrDefaultAsync(report => report.Id == reportId, cancellationToken);

    public Task<bool> ExistsAsync(Guid reporterId, ModerationTarget target, CancellationToken cancellationToken) =>
        context.Reports.AsNoTracking().AnyAsync(
            report => report.ReporterId == reporterId && report.TargetType == target.Type && report.TargetId == target.Id,
            cancellationToken);

    public Task<int> CountFiledSinceAsync(Guid reporterId, DateTime sinceUtc, CancellationToken cancellationToken) =>
        context.Reports.AsNoTracking()
            .CountAsync(report => report.ReporterId == reporterId && report.CreatedAtUtc >= sinceUtc, cancellationToken);

    public async Task<IReadOnlyList<Report>> ListFiledByAsync(Guid reporterId, CancellationToken cancellationToken) =>
        await context.Reports.Where(report => report.ReporterId == reporterId).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Report>> ListNotifierDataResolvedBeforeAsync(
        DateTime cutoffUtc,
        CancellationToken cancellationToken) =>
        await context.Reports
            .Where(report => report.ResolvedAtUtc < cutoffUtc
                && (report.NotifierEmail != null || report.NotifierName != null))
            .ToListAsync(cancellationToken);
}
