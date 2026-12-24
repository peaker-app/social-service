namespace SocialService.Application.Abstractions;

public sealed record ClubPeakMemberListRequest(ClubMemberListRequest Members, Guid PeakId);
