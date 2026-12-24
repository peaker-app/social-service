using SocialService.Application.Abstractions;
using SocialService.Domain.Clubs;

namespace SocialService.Application.Clubs;

public static class ClubMappings
{
    public static ClubDetailResponse ToDetail(this Club club, Guid? viewerId, ClubStats stats, IClubAvatarUrlSigner signer)
    {
        ClubMembership? membership = club.MembershipOf(viewerId);
        bool cardOnly = !club.ShowsContentTo(viewerId);

        return new ClubDetailResponse(
            club.Id,
            club.Slug,
            club.Name,
            signer.Sign(club.AvatarPublicId, club.Visibility),
            club.Visibility.ToString(),
            club.JoinPolicy.ToString(),
            club.ActiveMemberCount,
            club.IsHidden,
            cardOnly ? null : club.Description,
            membership is { IsActive: true } ? membership.Role.ToString() : null,
            membership?.Status.ToString(),
            cardOnly,
            cardOnly ? 0 : stats.TotalAscents,
            cardOnly ? 0 : stats.DistinctPeaks);
    }
}
