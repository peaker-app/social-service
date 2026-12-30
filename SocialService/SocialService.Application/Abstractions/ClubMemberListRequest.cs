using Common.Application.Pagination;

namespace SocialService.Application.Abstractions;

public sealed record ClubMemberListRequest(Guid ClubId, Guid? RequesterId, bool RequesterIsMember, PageRequest Page);
