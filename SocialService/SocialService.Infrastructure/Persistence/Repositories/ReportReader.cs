using Common.Application.Pagination;
using Microsoft.EntityFrameworkCore;
using SocialService.Application.Abstractions;
using SocialService.Application.Moderation.ListReports;
using SocialService.Application.Users.ExportMySocialData;
using SocialService.Domain.Moderation;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed class ReportReader(SocialDbContext context) : IReportReader
{
    public async Task<PagedResult<ReportListItemResponse>> ListAsync(
        ReportStatus? status,
        PageRequest page,
        CancellationToken cancellationToken)
    {
        IQueryable<Report> reports = context.Reports.AsNoTracking()
            .Where(report => status == null || report.Status == status);
        int totalCount = await reports.CountAsync(cancellationToken);

        List<Report> rows = await reports
            .OrderBy(report => report.CreatedAtUtc)
            .ThenBy(report => report.Id)
            .Skip(page.Skip)
            .Take(page.Size)
            .ToListAsync(cancellationToken);

        return new PagedResult<ReportListItemResponse>([.. rows.Select(ToListItem)], page.Page, page.Size, totalCount);
    }

    public async Task<IReadOnlyList<FiledReportResponse>> ListFiledByAsync(Guid reporterId, CancellationToken cancellationToken) =>
        await context.Reports.AsNoTracking()
            .Where(report => report.ReporterId == reporterId)
            .OrderByDescending(report => report.CreatedAtUtc)
            .Select(report => new FiledReportResponse(
                report.Id,
                report.TargetType!.Value.ToString(),
                report.TargetId!.Value,
                report.Reason.ToString(),
                report.Details,
                report.Status.ToString(),
                report.Resolution == null ? null : report.Resolution.Value.ToString(),
                report.CreatedAtUtc))
            .ToListAsync(cancellationToken);

    private static ReportListItemResponse ToListItem(Report report) =>
        new(
            report.Id,
            report.Source.ToString(),
            report is { TargetType: { } type, TargetId: { } id }
                ? new ReportTargetResponse(type.ToString(), id, report.TargetAscentId, report.TargetOwnerId)
                : null,
            report.Reason.ToString(),
            report.Details,
            report.IsExternalNotice
                ? new ReportNotifierResponse(report.NotifierName, report.NotifierEmail, report.ContentUrl, report.NotifierLocale)
                : null,
            report.Status.ToString(),
            report.Resolution?.ToString(),
            report.AssignedTo,
            report.CreatedAtUtc,
            report.ResolvedAtUtc);
}
