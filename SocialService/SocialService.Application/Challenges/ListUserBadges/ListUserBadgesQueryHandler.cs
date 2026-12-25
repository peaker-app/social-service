using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Abstractions;
using SocialService.Application.Follows;

namespace SocialService.Application.Challenges.ListUserBadges;

internal sealed class ListUserBadgesQueryHandler(FollowListAccess access, IChallengeReader challengeReader)
    : IQueryHandler<ListUserBadgesQuery, IReadOnlyList<BadgeResponse>>
{
    public async Task<Result<IReadOnlyList<BadgeResponse>>> Handle(ListUserBadgesQuery query, CancellationToken cancellationToken)
    {
        Result allowed = await access.EnsureCanListAsync(query.UserId, query.RequesterId, cancellationToken);

        return allowed.IsFailure
            ? Result.Failure<IReadOnlyList<BadgeResponse>>(allowed.Error)
            : Result.Success(await challengeReader.ListBadgesAsync(query.UserId, cancellationToken));
    }
}
