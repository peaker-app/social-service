using Common.Application.Messaging;
using Common.Application.Pagination;
using Common.Domain.Results;
using SocialService.Application.Abstractions;
using SocialService.Application.Kudos.Access;
using SocialService.Domain.FeedAscents;

namespace SocialService.Application.Kudos.GetKudos;

internal sealed class GetKudosQueryHandler(FeedAscentAccess ascentAccess, IKudoReader kudoReader)
    : IQueryHandler<GetKudosQuery, KudosResponse>
{
    public async Task<Result<KudosResponse>> Handle(GetKudosQuery query, CancellationToken cancellationToken)
    {
        Result page = query.Page.Validate();

        if (page.IsFailure)
        {
            return Result.Failure<KudosResponse>(page.Error);
        }

        Result<FeedAscent> ascent = await ascentAccess.EnsureVisibleAsync(query.AscentId, query.RequesterId, cancellationToken);

        if (ascent.IsFailure)
        {
            return Result.Failure<KudosResponse>(ascent.Error);
        }

        PagedResult<KudoGiverResponse> givers = await kudoReader.ListGiversAsync(
            new KudoListRequest(query.AscentId, query.RequesterId, query.Page), cancellationToken);
        bool hasKudoed = query.RequesterId is Guid requester
            && await kudoReader.HasGivenAsync(query.AscentId, requester, cancellationToken);

        return new KudosResponse(givers.TotalCount, hasKudoed, givers);
    }
}
