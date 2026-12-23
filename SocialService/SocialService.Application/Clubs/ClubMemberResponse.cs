namespace SocialService.Application.Clubs;

public sealed record ClubMemberResponse(Guid? UserId, string Role, DateTime? JoinedAtUtc);
