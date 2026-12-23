using Common.Application.Messaging;

namespace SocialService.Application.Clubs.GetClub;

public sealed record GetClubQuery(string Slug, Guid? RequesterId) : IQuery<ClubDetailResponse>;
