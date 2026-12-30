using Common.Application.Messaging;
using Common.Application.Pagination;
using Common.Domain.Results;
using SocialService.Application.Abstractions;

namespace SocialService.Application.Challenges.ListAdminChallenges;

internal sealed class ListAdminChallengesQueryHandler(IChallengeReader challengeReader)
    : IQueryHandler<ListAdminChallengesQuery, PagedResult<AdminChallengeResponse>>
{
    public async Task<Result<PagedResult<AdminChallengeResponse>>> Handle(
        ListAdminChallengesQuery query,
        CancellationToken cancellationToken)
    {
        Result page = query.Page.Validate();

        return page.IsFailure
            ? Result.Failure<PagedResult<AdminChallengeResponse>>(page.Error)
            : await challengeReader.ListForAdminAsync(query.Page, cancellationToken);
    }
}
