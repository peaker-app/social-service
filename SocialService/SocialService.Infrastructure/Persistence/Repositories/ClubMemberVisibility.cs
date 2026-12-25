using Microsoft.EntityFrameworkCore;
using SocialService.Domain.Clubs;
using SocialService.Domain.Profiles;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal static class ClubMemberVisibility
{
    public static IQueryable<Guid> Members(SocialDbContext context, Guid clubId) =>
        context.Set<ClubMembership>().AsNoTracking()
            .Where(membership => membership.ClubId == clubId && membership.Status == ClubMembershipStatus.Active)
            .Select(membership => membership.UserId);

    public static IQueryable<ClubMembership> Nameable(SocialDbContext context, Guid clubId, Guid? requesterId, bool requesterIsMember) =>
        context.Set<ClubMembership>().AsNoTracking()
            .Where(membership => membership.ClubId == clubId && membership.Status == ClubMembershipStatus.Active)
            .Where(membership => membership.UserId == requesterId || !context.Profiles.Any(profile =>
                profile.Id == membership.UserId
                && (profile.ModerationStatus == ProfileModerationStatus.Hidden
                    || (!requesterIsMember && profile.Visibility == ProfileVisibility.Private))));
}
