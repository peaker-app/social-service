using Common.Application.Pagination;

namespace SocialService.Application.Clubs.ListClubRanking;

public sealed record ClubRankingFilter(string? Metric, string? Period, PageRequest Page);
