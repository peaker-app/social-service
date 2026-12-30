using Common.Application.Messaging;

namespace SocialService.Application.Clubs.GetMyClubs;

public sealed record GetMyClubsQuery(Guid UserId) : IQuery<MyClubsResponse>;
