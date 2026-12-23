using SocialService.Application.Abstractions;
using SocialService.Domain.Clubs;

namespace SocialService.Application.Clubs;

public static class ClubAvatarLinks
{
    private static readonly TimeSpan PublicClub = TimeSpan.FromHours(24);
    private static readonly TimeSpan PrivateClub = TimeSpan.FromMinutes(10);

    public static string? Sign(this IClubAvatarUrlSigner signer, string? publicId, ClubVisibility visibility) =>
        publicId is null ? null : signer.Sign(publicId, visibility is ClubVisibility.Public ? PublicClub : PrivateClub);
}
