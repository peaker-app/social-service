using Common.Application.Messaging;
using Common.Application.Pagination;
using Common.Domain.Results;
using SocialService.Application.Abstractions;
using SocialService.Domain.Moderation;
using SocialService.Domain.Common;

namespace SocialService.Application.Moderation.ListReports;

internal sealed class ListReportsQueryHandler(IReportReader reportReader)
    : IQueryHandler<ListReportsQuery, PagedResult<ReportListItemResponse>>
{
    public async Task<Result<PagedResult<ReportListItemResponse>>> Handle(
        ListReportsQuery query,
        CancellationToken cancellationToken)
    {
        Result page = query.Page.Validate();

        if (page.IsFailure)
        {
            return Result.Failure<PagedResult<ReportListItemResponse>>(page.Error);
        }

        ReportStatus? status = null;

        if (query.Status is not null)
        {
            if (!EnumCatalog.TryParse(query.Status, out ReportStatus parsed))
            {
                return Result.Failure<PagedResult<ReportListItemResponse>>(ModerationErrors.StatusInvalid);
            }

            status = parsed;
        }

        return await reportReader.ListAsync(status, query.Page, cancellationToken);
    }
}
