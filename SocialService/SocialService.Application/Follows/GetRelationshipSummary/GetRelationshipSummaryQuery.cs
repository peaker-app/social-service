using Common.Application.Messaging;

namespace SocialService.Application.Follows.GetRelationshipSummary;

public sealed record GetRelationshipSummaryQuery(Guid OwnerId, Guid? RequesterId) : IQuery<RelationshipSummaryResponse>;
