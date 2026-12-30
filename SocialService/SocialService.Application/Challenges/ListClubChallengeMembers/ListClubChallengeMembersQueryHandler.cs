using Common.Application.Messaging;
using Common.Application.Pagination;
using Common.Domain.Results;
using SocialService.Application.Abstractions;
using SocialService.Domain.Challenges;
using SocialService.Domain.Clubs;

namespace SocialService.Application.Challenges.ListClubChallengeMembers;

internal sealed class ListClubChallengeMembersQueryHandler(
    IClubRepository clubRepository,
    IChallengeRepository challengeRepository,
    IChallengeReader challengeReader,
    ChallengeProgressCalculator progressCalculator)
    : IQueryHandler<ListClubChallengeMembersQuery, PagedResult<ClubChallengeMemberResponse>>
{
    public async Task<Result<PagedResult<ClubChallengeMemberResponse>>> Handle(
        ListClubChallengeMembersQuery query,
        CancellationToken cancellationToken)
    {
        Result page = query.Page.Validate();

        if (page.IsFailure)
        {
            return Result.Failure<PagedResult<ClubChallengeMemberResponse>>(page.Error);
        }

        Club? club = await clubRepository.GetAsync(query.ClubId, cancellationToken);
        Challenge? challenge = await challengeRepository.GetAsync(query.ChallengeId, cancellationToken);

        if (club is null || !club.IsReadableBy(query.RequesterId))
        {
            return Result.Failure<PagedResult<ClubChallengeMemberResponse>>(ClubErrors.NotFound);
        }

        return challenge is { IsPublished: true }
            ? await MembersAsync(club, challenge, query, cancellationToken)
            : Result.Failure<PagedResult<ClubChallengeMemberResponse>>(ChallengeErrors.NotFound);
    }

    private async Task<PagedResult<ClubChallengeMemberResponse>> MembersAsync(
        Club club,
        Challenge challenge,
        ListClubChallengeMembersQuery query,
        CancellationToken cancellationToken)
    {
        PagedResult<ClubChallengeParticipantRow> rows = await challengeReader.ListClubParticipantsAsync(
            new ClubChallengeMemberListRequest(club.Id, challenge.Id, query.RequesterId, club.IsActiveMember(query.RequesterId), query.Page),
            cancellationToken);
        IReadOnlyDictionary<Guid, int> progress = await progressCalculator.ProgressAsync(
            challenge, [.. rows.Items.Select(row => new ChallengeParticipant(row.UserId, row.JoinedOn))], cancellationToken);

        List<ClubChallengeMemberResponse> items =
        [
            .. rows.Items.Select(row => new ClubChallengeMemberResponse(
                row.BlocksRequester ? null : row.UserId,
                progress.GetValueOrDefault(row.UserId),
                row.BadgeEarnedAtUtc))
        ];

        return new PagedResult<ClubChallengeMemberResponse>(items, rows.Page, rows.Size, rows.TotalCount);
    }
}
