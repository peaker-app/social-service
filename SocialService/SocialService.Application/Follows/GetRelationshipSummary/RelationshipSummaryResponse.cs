namespace SocialService.Application.Follows.GetRelationshipSummary;

public sealed record RelationshipSummaryResponse(
    Guid UserId,
    int FollowersCount,
    int FollowingCount,
    string? Relationship);
