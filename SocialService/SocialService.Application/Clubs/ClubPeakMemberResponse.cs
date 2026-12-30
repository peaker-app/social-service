namespace SocialService.Application.Clubs;

public sealed record ClubPeakMemberResponse(Guid? UserId, int AscentCount, DateOnly LastAscentDate);
