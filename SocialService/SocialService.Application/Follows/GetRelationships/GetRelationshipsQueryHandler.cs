using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Abstractions;
using SocialService.Application.Follows.GetRelationship;
using SocialService.Domain.Common;

namespace SocialService.Application.Follows.GetRelationships;

internal sealed class GetRelationshipsQueryHandler(IRelationshipReader reader)
    : IQueryHandler<GetRelationshipsQuery, IReadOnlyList<RelationshipResponse>>
{
    public async Task<Result<IReadOnlyList<RelationshipResponse>>> Handle(
        GetRelationshipsQuery query,
        CancellationToken cancellationToken)
    {
        Guid[] ownerIds = [.. query.OwnerIds.Distinct()];

        if (ownerIds.Length is 0 or > RelationshipBatch.MaxOwners)
        {
            return Result.Failure<IReadOnlyList<RelationshipResponse>>(SocialErrors.RelationshipBatchInvalid);
        }

        return Result.Success(await reader.ResolveAsync(query.ViewerId, ownerIds, cancellationToken));
    }
}
