namespace SocialService.Application.Clubs;

public sealed record ClubDetailResponse(
    Guid Id,
    string Slug,
    string Name,
    string? AvatarUrl,
    string Visibility,
    string JoinPolicy,
    int MemberCount,
    bool IsHidden,
    string? Description,
    string? MyRole,
    string? MyStatus,
    bool IsCardOnly,
    int TotalAscents,
    int DistinctPeaks);
