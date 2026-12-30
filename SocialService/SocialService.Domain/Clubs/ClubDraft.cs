namespace SocialService.Domain.Clubs;

public sealed record ClubDraft(
    string? Name,
    string? Slug,
    string? Description,
    ClubVisibility Visibility,
    ClubJoinPolicy JoinPolicy);
