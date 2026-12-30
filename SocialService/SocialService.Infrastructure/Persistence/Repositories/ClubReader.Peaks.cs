using Common.Application.Pagination;
using Microsoft.EntityFrameworkCore;
using SocialService.Application.Abstractions;
using SocialService.Application.Clubs;
using SocialService.Domain.Clubs;
using SocialService.Domain.FeedAscents;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed partial class ClubReader
{
    public async Task<PagedResult<ClubPeakResponse>> ListPeaksAsync(Guid clubId, PageRequest page, CancellationToken cancellationToken)
    {
        IQueryable<PeakRow> peaks = PeaksOf(clubId);
        int totalCount = await peaks.CountAsync(cancellationToken);

        List<ClubPeakResponse> items = await peaks
            .OrderByDescending(peak => peak.Members)
            .ThenByDescending(peak => peak.Ascents)
            .ThenBy(peak => peak.PeakName)
            .ThenBy(peak => peak.PeakId)
            .Skip(page.Skip)
            .Take(page.Size)
            .Select(peak => new ClubPeakResponse(peak.PeakId, peak.PeakName!, peak.PeakAltitudeMeters ?? 0, peak.Members, peak.Ascents))
            .ToListAsync(cancellationToken);

        return new PagedResult<ClubPeakResponse>(items, page.Page, page.Size, totalCount);
    }

    public async Task<PagedResult<ClubPeakMemberResponse>> ListPeakMembersAsync(
        ClubPeakMemberListRequest request,
        CancellationToken cancellationToken)
    {
        ClubMemberListRequest members = request.Members;
        IQueryable<ClimberRow> climbers = ClimbersOf(request);
        int totalCount = await climbers.CountAsync(cancellationToken);

        List<ClubPeakMemberResponse> items = await climbers
            .OrderByDescending(climber => climber.Ascents)
            .ThenByDescending(climber => climber.Last)
            .ThenBy(climber => climber.UserId)
            .Skip(members.Page.Skip)
            .Take(members.Page.Size)
            .Select(climber => new ClubPeakMemberResponse(
                context.Blocks.Any(block => block.BlockerId == climber.UserId && block.BlockedId == members.RequesterId)
                    ? null
                    : climber.UserId,
                climber.Ascents,
                climber.Last))
            .ToListAsync(cancellationToken);

        return new PagedResult<ClubPeakMemberResponse>(items, members.Page.Page, members.Page.Size, totalCount);
    }

    public async Task<ClubStats> GetStatsAsync(Guid clubId, CancellationToken cancellationToken)
    {
        IQueryable<FeedAscent> ascents = PublicAscentsOf(clubId);
        int totalAscents = await ascents.CountAsync(cancellationToken);
        int distinctPeaks = await ascents.Select(ascent => ascent.PeakId).Distinct().CountAsync(cancellationToken);

        return new ClubStats(totalAscents, distinctPeaks);
    }

    private IQueryable<PeakRow> PeaksOf(Guid clubId) =>
        PublicAscentsOf(clubId)
            .GroupBy(ascent => new { ascent.PeakId, ascent.PeakName, ascent.PeakAltitudeMeters })
            .Select(group => new PeakRow
            {
                PeakId = group.Key.PeakId,
                PeakName = group.Key.PeakName,
                PeakAltitudeMeters = group.Key.PeakAltitudeMeters,
                Members = group.Select(ascent => ascent.UserId).Distinct().Count(),
                Ascents = group.Count()
            });

    private IQueryable<ClimberRow> ClimbersOf(ClubPeakMemberListRequest request)
    {
        IQueryable<ClubMembership> nameable = NameableMembers(request.Members);

        return PublicAscentsOf(request.Members.ClubId)
            .Where(ascent => ascent.PeakId == request.PeakId && nameable.Any(membership => membership.UserId == ascent.UserId))
            .GroupBy(ascent => ascent.UserId)
            .Select(group => new ClimberRow
            {
                UserId = group.Key,
                Ascents = group.Count(),
                Last = group.Max(ascent => ascent.AscentDate)
            });
    }

    private IQueryable<FeedAscent> PublicAscentsOf(Guid clubId) =>
        context.FeedAscents.AsNoTracking()
            .Where(ascent => !ascent.IsDeleted
                && ascent.ModerationStatus == FeedModerationStatus.Visible
                && ascent.Visibility == FeedVisibility.Public
                && ascent.RegisteredAtUtc != null
                && ascent.PeakName != null)
            .Where(ascent => context.Set<ClubMembership>().Any(membership =>
                membership.ClubId == clubId
                && membership.UserId == ascent.UserId
                && membership.Status == ClubMembershipStatus.Active));

    private sealed class PeakRow
    {
        public Guid PeakId { get; init; }

        public string? PeakName { get; init; }

        public int? PeakAltitudeMeters { get; init; }

        public int Members { get; init; }

        public int Ascents { get; init; }
    }

    private sealed class ClimberRow
    {
        public Guid UserId { get; init; }

        public int Ascents { get; init; }

        public DateOnly Last { get; init; }
    }
}
