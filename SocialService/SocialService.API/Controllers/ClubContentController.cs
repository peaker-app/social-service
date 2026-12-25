using Common.API.Results;
using Common.Application.Abstractions;
using Common.Application.Pagination;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SocialService.API.Requests;
using SocialService.Application.Challenges;
using SocialService.Application.Challenges.ListClubChallengeMembers;
using SocialService.Application.Challenges.ListClubChallenges;
using SocialService.Application.Clubs;
using SocialService.Application.Clubs.ListClubPeakMembers;
using SocialService.Application.Clubs.ListClubPeaks;
using SocialService.Application.Feed.GetFeed;

namespace SocialService.API.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/social/clubs/{clubId:guid}")]
public sealed class ClubContentController(ISender sender, IUserContext userContext) : ControllerBase
{
    [HttpGet("peaks")]
    [ProducesResponseType(typeof(PagedResult<ClubPeakResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Peaks(Guid clubId, [FromQuery] PageQueryRequest request, CancellationToken cancellationToken) =>
        (await sender.Send(new ListClubPeaksQuery(clubId, CurrentUserOrNull, request.ToPageRequest()), cancellationToken)).ToActionResult();

    [HttpGet("peaks/{peakId:guid}/members")]
    [ProducesResponseType(typeof(PagedResult<ClubPeakMemberResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> PeakMembers(
        Guid clubId,
        Guid peakId,
        [FromQuery] PageQueryRequest request,
        CancellationToken cancellationToken) =>
        (await sender.Send(new ListClubPeakMembersQuery(clubId, peakId, CurrentUserOrNull, request.ToPageRequest()), cancellationToken))
            .ToActionResult();

    [HttpGet("activity")]
    [ProducesResponseType(typeof(CursorPage<FeedItemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Activity(Guid clubId, [FromQuery] ClubActivityQueryRequest request, CancellationToken cancellationToken) =>
        (await sender.Send(request.ToQuery(clubId, CurrentUserOrNull), cancellationToken)).ToActionResult();

    [HttpGet("challenges")]
    [ProducesResponseType(typeof(IReadOnlyList<ClubChallengeResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Challenges(Guid clubId, CancellationToken cancellationToken) =>
        (await sender.Send(new ListClubChallengesQuery(clubId, CurrentUserOrNull), cancellationToken)).ToActionResult();

    [HttpGet("challenges/{challengeId:guid}/members")]
    [ProducesResponseType(typeof(PagedResult<ClubChallengeMemberResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChallengeMembers(
        Guid clubId,
        Guid challengeId,
        [FromQuery] PageQueryRequest request,
        CancellationToken cancellationToken) =>
        (await sender.Send(new ListClubChallengeMembersQuery(clubId, challengeId, CurrentUserOrNull, request.ToPageRequest()), cancellationToken))
            .ToActionResult();

    [HttpGet("ranking")]
    [ProducesResponseType(typeof(ClubRankingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Ranking(Guid clubId, [FromQuery] ClubRankingQueryRequest request, CancellationToken cancellationToken) =>
        (await sender.Send(request.ToQuery(clubId, CurrentUserOrNull), cancellationToken)).ToActionResult();

    private Guid? CurrentUserOrNull => userContext.IsAuthenticated ? userContext.UserId : null;
}
