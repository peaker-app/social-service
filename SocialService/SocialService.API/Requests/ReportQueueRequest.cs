using Common.Application.Pagination;
using SocialService.Application.Moderation.ListReports;

namespace SocialService.API.Requests;

public sealed record ReportQueueRequest(string? Status = null, int Page = PageRequest.MinPage, int Size = PageRequest.DefaultSize)
{
    public ListReportsQuery ToQuery() => new(Status, new PageRequest(Page, Size));
}
