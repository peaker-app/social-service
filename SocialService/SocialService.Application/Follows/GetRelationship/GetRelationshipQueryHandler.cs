using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Domain.Follows;

namespace SocialService.Application.Follows.GetRelationship;

internal sealed class GetRelationshipQueryHandler(IFollowRepository followRepository)
    : IQueryHandler<GetRelationshipQuery, RelationshipResponse>
{
    public async Task<Result<RelationshipResponse>> Handle(GetRelationshipQuery query, CancellationToken cancellationToken)
    {
        Follow? follow = await followRepository.GetAsync(query.ViewerId, query.OwnerId, cancellationToken);

        return new RelationshipResponse(query.OwnerId, follow is { IsAccepted: true }, Blocked: false);
    }
}
