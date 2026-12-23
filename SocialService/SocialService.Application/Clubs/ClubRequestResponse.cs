namespace SocialService.Application.Clubs;

public sealed record ClubRequestResponse(Guid UserId, DateTime RequestedAtUtc);
