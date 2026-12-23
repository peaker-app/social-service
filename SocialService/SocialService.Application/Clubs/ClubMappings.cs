using SocialService.Domain.Clubs;

namespace SocialService.Application.Clubs;

public static class ClubMappings
{
    public static ClubDetailResponse ToDetail(this Club club, Guid? viewerId)
    {
        ClubMembership? membership = club.MembershipOf(viewerId);
        bool cardOnly = !club.ShowsContentTo(viewerId);

        return new ClubDetailResponse(
            club.Id,
            club.Slug,
            club.Name,
            null,
            club.Visibility.ToString(),
            club.JoinPolicy.ToString(),
            club.ActiveMemberCount,
            club.IsHidden,
            cardOnly ? null : club.Description,
            membership is { IsActive: true } ? membership.Role.ToString() : null,
            membership?.Status.ToString(),
            cardOnly,
            0,
            0);
    }
}
