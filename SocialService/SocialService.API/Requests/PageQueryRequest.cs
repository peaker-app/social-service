using Common.Application.Pagination;

namespace SocialService.API.Requests;

public sealed record PageQueryRequest(int Page = PageRequest.MinPage, int Size = PageRequest.DefaultSize)
{
    public PageRequest ToPageRequest() => new(Page, Size);
}
