using Common.Application.Pagination;
using SocialService.Application.Moderation.ListReports;
using SocialService.Application.Users.ExportMySocialData;
using SocialService.Domain.Moderation;

namespace SocialService.Application.Abstractions;

public interface IReportReader
{
    Task<PagedResult<ReportListItemResponse>> ListAsync(ReportStatus? status, PageRequest page, CancellationToken cancellationToken);

    Task<IReadOnlyList<FiledReportResponse>> ListFiledByAsync(Guid reporterId, CancellationToken cancellationToken);
}
