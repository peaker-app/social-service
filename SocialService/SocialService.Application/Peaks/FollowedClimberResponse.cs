namespace SocialService.Application.Peaks;

public sealed record FollowedClimberResponse(Guid UserId, int AscentCount, DateOnly LastAscentDate);
