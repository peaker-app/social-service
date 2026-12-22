using Common.Application.Messaging;
using SocialService.Application.Follows.GetRelationship;

namespace SocialService.Application.Follows.GetRelationships;

public sealed record GetRelationshipsQuery(Guid ViewerId, IReadOnlyCollection<Guid> OwnerIds)
    : IQuery<IReadOnlyList<RelationshipResponse>>;
