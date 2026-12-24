using Common.Application.Messaging;
using Common.Application.Pagination;
using Common.Domain.Results;
using SocialService.Application.Abstractions;

namespace SocialService.Application.Peaks.ListFollowedClimbers;

internal sealed class ListFollowedClimbersQueryHandler(IFeedReader feedReader)
    : IQueryHandler<ListFollowedClimbersQuery, PagedResult<FollowedClimberResponse>>
{
    public async Task<Result<PagedResult<FollowedClimberResponse>>> Handle(
        ListFollowedClimbersQuery query,
        CancellationToken cancellationToken)
    {
        Result page = query.Page.Validate();

        if (page.IsFailure)
        {
            return Result.Failure<PagedResult<FollowedClimberResponse>>(page.Error);
        }

        return await feedReader.ListFollowedClimbersAsync(
            new FollowedClimberListRequest(query.PeakId, query.RequesterId, query.Page),
            cancellationToken);
    }
}
