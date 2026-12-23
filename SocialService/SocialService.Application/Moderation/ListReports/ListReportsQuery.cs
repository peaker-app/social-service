using Common.Application.Messaging;
using Common.Application.Pagination;

namespace SocialService.Application.Moderation.ListReports;

public sealed record ListReportsQuery(string? Status, PageRequest Page) : IQuery<PagedResult<ReportListItemResponse>>;
