namespace SocialService.Application.Clubs;

public sealed record MyClubsResponse(IReadOnlyList<MyClubResponse> Memberships, IReadOnlyList<ClubCardResponse> PendingRequests);

public sealed record MyClubResponse(ClubCardResponse Club, string Role, DateTime? JoinedAtUtc);
