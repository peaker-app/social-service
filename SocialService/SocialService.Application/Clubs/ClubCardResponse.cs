namespace SocialService.Application.Clubs;

public sealed record ClubCardResponse(
    Guid Id,
    string Slug,
    string Name,
    string? AvatarUrl,
    string Visibility,
    string JoinPolicy,
    int MemberCount,
    bool IsHidden);
