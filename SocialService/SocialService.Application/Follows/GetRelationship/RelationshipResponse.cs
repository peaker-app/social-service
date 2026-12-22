namespace SocialService.Application.Follows.GetRelationship;

public sealed record RelationshipResponse(Guid OwnerId, bool Follows, bool Blocked, bool BlockedByViewer);
