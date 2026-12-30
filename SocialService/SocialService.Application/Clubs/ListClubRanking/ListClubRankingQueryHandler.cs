using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Application.Pagination;
using Common.Domain.Results;
using SocialService.Application.Abstractions;
using SocialService.Domain.Clubs;
using SocialService.Domain.Rankings;

namespace SocialService.Application.Clubs.ListClubRanking;

internal sealed class ListClubRankingQueryHandler(
    IClubRepository clubRepository,
    IClubReader clubReader,
    IBlockReader blockReader,
    IDateTimeProvider dateTimeProvider)
    : IQueryHandler<ListClubRankingQuery, ClubRankingResponse>
{
    public async Task<Result<ClubRankingResponse>> Handle(ListClubRankingQuery query, CancellationToken cancellationToken)
    {
        Result page = query.Filter.Page.Validate();
        Result<RankingScope> scope = RankingScope.Parse(query.Filter.Metric, query.Filter.Period, dateTimeProvider.Today);

        if (page.IsFailure || scope.IsFailure)
        {
            return Result.Failure<ClubRankingResponse>(page.IsFailure ? page.Error : scope.Error);
        }

        Club? club = await clubRepository.GetAsync(query.ClubId, cancellationToken);

        return club is null || !club.IsReadableBy(query.RequesterId)
            ? Result.Failure<ClubRankingResponse>(ClubErrors.NotFound)
            : await BuildAsync(new RankingRequest(club, query, scope.Value), cancellationToken);
    }

    private async Task<ClubRankingResponse> BuildAsync(RankingRequest request, CancellationToken cancellationToken)
    {
        Ranking ranking = Ranking.Of(await clubReader.ListRankingValuesAsync(request.Club.Id, request.Scope, cancellationToken));
        PageRequest page = request.Query.Filter.Page;
        IReadOnlyList<RankingEntry> entries = ranking.Page(page.Skip, page.Size);
        IReadOnlySet<Guid> blockers = await BlockersAsync(request.Query.RequesterId, entries, cancellationToken);
        List<ClubRankingEntryResponse> items = [.. entries.Select(entry =>
            new ClubRankingEntryResponse(entry.Position, blockers.Contains(entry.UserId) ? null : entry.UserId, entry.Value))];

        return new ClubRankingResponse(
            request.Scope.Metric.ToString(),
            (request.Scope.Year is null ? RankingPeriod.AllTime : RankingPeriod.Year).ToString(),
            new PagedResult<ClubRankingEntryResponse>(items, page.Page, page.Size, ranking.Count),
            await MeAsync(request, ranking, cancellationToken));
    }

    private async Task<IReadOnlySet<Guid>> BlockersAsync(Guid? requesterId, IReadOnlyList<RankingEntry> entries, CancellationToken cancellationToken) =>
        requesterId is Guid requester && entries.Count > 0
            ? await blockReader.ListBlockersAmongAsync(requester, [.. entries.Select(entry => entry.UserId)], cancellationToken)
            : new HashSet<Guid>();

    private async Task<MyClubRankingResponse?> MeAsync(RankingRequest request, Ranking ranking, CancellationToken cancellationToken)
    {
        Guid? requesterId = request.Query.RequesterId;

        if (request.Club.MembershipOf(requesterId) is not { IsActive: true } membership)
        {
            return null;
        }

        if (!membership.ShowInRanking)
        {
            return new MyClubRankingResponse(null, await clubReader.GetRankingValueAsync(request.Club.Id, membership.UserId, request.Scope, cancellationToken), false);
        }

        RankingEntry? mine = ranking.EntryOf(membership.UserId);

        return new MyClubRankingResponse(mine?.Position, mine?.Value ?? 0, true);
    }

    private sealed record RankingRequest(Club Club, ListClubRankingQuery Query, RankingScope Scope);
}
