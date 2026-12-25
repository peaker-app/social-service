namespace SocialService.Application.Clubs;

public sealed record ClubRankingEntryResponse(int Position, Guid? UserId, long Value);
