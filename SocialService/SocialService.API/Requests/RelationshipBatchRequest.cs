using SocialService.Application.Follows.GetRelationships;

namespace SocialService.API.Requests;

public sealed record RelationshipBatchRequest(Guid ViewerId, IReadOnlyList<Guid> OwnerIds)
{
    public GetRelationshipsQuery ToQuery() => new(ViewerId, OwnerIds ?? []);
}
