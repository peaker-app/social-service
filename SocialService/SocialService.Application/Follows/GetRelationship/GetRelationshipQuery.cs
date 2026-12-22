using Common.Application.Messaging;

namespace SocialService.Application.Follows.GetRelationship;

public sealed record GetRelationshipQuery(Guid ViewerId, Guid OwnerId) : IQuery<RelationshipResponse>;
