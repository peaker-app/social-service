using Common.Application.Pagination;
using Microsoft.EntityFrameworkCore;
using SocialService.Application.Abstractions;
using SocialService.Application.Clubs;
using SocialService.Domain.Clubs;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed class ClubReader(SocialDbContext context) : IClubReader
{
    public async Task<PagedResult<ClubCardResponse>> SearchAsync(ClubSearchRequest request, CancellationToken cancellationToken)
    {
        IQueryable<Club> clubs = Matching(request.Term);
        int totalCount = await clubs.CountAsync(cancellationToken);

        List<ClubCardResponse> items = await clubs
            .Select(club => new
            {
                Club = club,
                Members = club.Memberships.Count(membership => membership.Status == ClubMembershipStatus.Active)
            })
            .OrderByDescending(row => row.Members)
            .ThenBy(row => row.Club.Name)
            .ThenBy(row => row.Club.Id)
            .Skip(request.Page.Skip)
            .Take(request.Page.Size)
            .Select(row => new ClubCardResponse(
                row.Club.Id,
                row.Club.Slug,
                row.Club.Name,
                null,
                row.Club.Visibility.ToString(),
                row.Club.JoinPolicy.ToString(),
                row.Members,
                false))
            .ToListAsync(cancellationToken);

        return new PagedResult<ClubCardResponse>(items, request.Page.Page, request.Page.Size, totalCount);
    }

    private IQueryable<Club> Matching(string? term)
    {
        IQueryable<Club> visible = context.Clubs.AsNoTracking()
            .Where(club => club.ModerationStatus == ClubModerationStatus.Visible);

        if (term is null)
        {
            return visible.Where(club => club.Visibility == ClubVisibility.Public);
        }

        string pattern = $"%{LikePattern.Escape(term)}%";

        return visible.Where(club =>
            EF.Functions.ILike(EF.Functions.Unaccent(club.Name), EF.Functions.Unaccent(pattern), LikePattern.EscapeCharacter));
    }
}
