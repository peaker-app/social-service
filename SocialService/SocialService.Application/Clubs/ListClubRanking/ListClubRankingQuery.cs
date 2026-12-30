using Common.Application.Messaging;

namespace SocialService.Application.Clubs.ListClubRanking;

public sealed record ListClubRankingQuery(Guid ClubId, Guid? RequesterId, ClubRankingFilter Filter) : IQuery<ClubRankingResponse>;
