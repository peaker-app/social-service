using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Abstractions;

namespace SocialService.Application.Follows.GetRelationship;

internal sealed class GetRelationshipQueryHandler(IRelationshipReader reader)
    : IQueryHandler<GetRelationshipQuery, RelationshipResponse>
{
    public async Task<Result<RelationshipResponse>> Handle(GetRelationshipQuery query, CancellationToken cancellationToken)
    {
        IReadOnlyList<RelationshipResponse> relationships =
            await reader.ResolveAsync(query.ViewerId, [query.OwnerId], cancellationToken);

        return relationships[0];
    }
}
