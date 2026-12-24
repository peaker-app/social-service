using Common.Application.Pagination;
using Microsoft.EntityFrameworkCore;
using SocialService.Application.Abstractions;
using SocialService.Application.Clubs;
using SocialService.Application.Users.ExportMySocialData;
using SocialService.Domain.Clubs;
using SocialService.Domain.Profiles;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed partial class ClubReader(SocialDbContext context, IClubAvatarUrlSigner avatarSigner) : IClubReader
{
    public async Task<PagedResult<ClubCardResponse>> SearchAsync(ClubSearchRequest request, CancellationToken cancellationToken)
    {
        IQueryable<Club> clubs = Matching(request.Term);
        int totalCount = await clubs.CountAsync(cancellationToken);

        var rows = await clubs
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
            .Select(row => new
            {
                row.Club.Id,
                row.Club.Slug,
                row.Club.Name,
                row.Club.AvatarPublicId,
                row.Club.Visibility,
                row.Club.JoinPolicy,
                row.Members
            })
            .ToListAsync(cancellationToken);

        List<ClubCardResponse> items =
        [
            .. rows.Select(row => new ClubCardResponse(
                row.Id,
                row.Slug,
                row.Name,
                avatarSigner.Sign(row.AvatarPublicId, row.Visibility),
                row.Visibility.ToString(),
                row.JoinPolicy.ToString(),
                row.Members,
                false))
        ];

        return new PagedResult<ClubCardResponse>(items, request.Page.Page, request.Page.Size, totalCount);
    }

    public async Task<PagedResult<ClubMemberResponse>> ListMembersAsync(ClubMemberListRequest request, CancellationToken cancellationToken)
    {
        IQueryable<ClubMembership> members = NameableMembers(request);
        int totalCount = await members.CountAsync(cancellationToken);

        List<ClubMemberResponse> items = await members
            .OrderBy(membership => membership.Role == ClubRole.Owner ? 0 : membership.Role == ClubRole.Admin ? 1 : 2)
            .ThenBy(membership => membership.JoinedAtUtc)
            .ThenBy(membership => membership.Id)
            .Skip(request.Page.Skip)
            .Take(request.Page.Size)
            .Select(membership => new ClubMemberResponse(
                context.Blocks.Any(block => block.BlockerId == membership.UserId && block.BlockedId == request.RequesterId)
                    ? null
                    : membership.UserId,
                membership.Role.ToString(),
                membership.JoinedAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResult<ClubMemberResponse>(items, request.Page.Page, request.Page.Size, totalCount);
    }

    public async Task<PagedResult<ClubRequestResponse>> ListRequestsAsync(Guid clubId, PageRequest page, CancellationToken cancellationToken)
    {
        IQueryable<ClubMembership> requests = context.Set<ClubMembership>().AsNoTracking()
            .Where(membership => membership.ClubId == clubId && membership.Status == ClubMembershipStatus.Requested);
        int totalCount = await requests.CountAsync(cancellationToken);

        List<ClubRequestResponse> items = await requests
            .OrderBy(membership => membership.CreatedAtUtc)
            .ThenBy(membership => membership.Id)
            .Skip(page.Skip)
            .Take(page.Size)
            .Select(membership => new ClubRequestResponse(membership.UserId, membership.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResult<ClubRequestResponse>(items, page.Page, page.Size, totalCount);
    }

    public async Task<IReadOnlyList<ClubInvitationResponse>> ListInvitationsAsync(Guid userId, CancellationToken cancellationToken) =>
        [.. (await MembershipRowsAsync(userId, cancellationToken))
            .Where(row => row.Status is ClubMembershipStatus.Invited && !row.Card.IsHidden)
            .Select(row => new ClubInvitationResponse(row.Card, row.CreatedAtUtc))];

    public async Task<MyClubsResponse> GetMineAsync(Guid userId, CancellationToken cancellationToken)
    {
        IReadOnlyList<MembershipRow> rows = await MembershipRowsAsync(userId, cancellationToken);

        return new MyClubsResponse(
            [.. rows.Where(row => row.Status is ClubMembershipStatus.Active && (!row.Card.IsHidden || row.Role is ClubRole.Owner))
                .Select(row => new MyClubResponse(row.Card, row.Role.ToString(), row.JoinedAtUtc))],
            [.. rows.Where(row => row.Status is ClubMembershipStatus.Requested && !row.Card.IsHidden).Select(row => row.Card)]);
    }

    public async Task<IReadOnlyList<ClubMembershipExportResponse>> ListMembershipsAsync(Guid userId, CancellationToken cancellationToken) =>
        [.. (await MembershipRowsAsync(userId, cancellationToken))
            .Select(row => new ClubMembershipExportResponse(
                row.Card.Id, row.Card.Name, row.Role.ToString(), row.Status.ToString(), row.JoinedAtUtc))];

    private async Task<IReadOnlyList<MembershipRow>> MembershipRowsAsync(Guid userId, CancellationToken cancellationToken)
    {
        List<MembershipRow> rows = await context.Set<ClubMembership>().AsNoTracking()
            .Where(membership => membership.UserId == userId)
            .Join(context.Clubs, membership => membership.ClubId, club => club.Id, (membership, club) => new MembershipRow(
                new ClubCardResponse(
                    club.Id,
                    club.Slug,
                    club.Name,
                    null,
                    club.Visibility.ToString(),
                    club.JoinPolicy.ToString(),
                    club.Memberships.Count(member => member.Status == ClubMembershipStatus.Active),
                    club.ModerationStatus == ClubModerationStatus.Hidden),
                membership.Role,
                membership.Status,
                membership.JoinedAtUtc,
                membership.CreatedAtUtc,
                club.AvatarPublicId,
                club.Visibility))
            .ToListAsync(cancellationToken);

        return [.. rows
            .Select(row => row with { Card = row.Card with { AvatarUrl = avatarSigner.Sign(row.AvatarPublicId, row.Visibility) } })
            .OrderBy(row => row.Card.Name, StringComparer.CurrentCulture)];
    }

    private IQueryable<ClubMembership> NameableMembers(ClubMemberListRequest request) =>
        context.Set<ClubMembership>().AsNoTracking()
            .Where(membership => membership.ClubId == request.ClubId && membership.Status == ClubMembershipStatus.Active)
            .Where(membership => membership.UserId == request.RequesterId || !context.Profiles.Any(profile =>
                profile.Id == membership.UserId
                && (profile.ModerationStatus == ProfileModerationStatus.Hidden
                    || (!request.RequesterIsMember && profile.Visibility == ProfileVisibility.Private))));

    private sealed record MembershipRow(
        ClubCardResponse Card,
        ClubRole Role,
        ClubMembershipStatus Status,
        DateTime? JoinedAtUtc,
        DateTime CreatedAtUtc,
        string? AvatarPublicId,
        ClubVisibility Visibility);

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
