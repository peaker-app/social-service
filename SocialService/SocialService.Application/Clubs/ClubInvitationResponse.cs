namespace SocialService.Application.Clubs;

public sealed record ClubInvitationResponse(ClubCardResponse Club, DateTime InvitedAtUtc);
