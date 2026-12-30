using Common.API.Results;
using Common.Application.Abstractions;
using Common.Application.Pagination;
using Common.Domain.Results;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SocialService.API.Requests;
using SocialService.Application.Clubs;
using SocialService.Application.Clubs.AcceptClubRequest;
using SocialService.Application.Clubs.ChangeClubMemberRole;
using SocialService.Application.Clubs.InviteToClub;
using SocialService.Application.Clubs.JoinClub;
using SocialService.Application.Clubs.LeaveClub;
using SocialService.Application.Clubs.ListClubMembers;
using SocialService.Application.Clubs.ListClubRequests;
using SocialService.Application.Clubs.RejectClubRequest;
using SocialService.Application.Clubs.RemoveClubMember;
using SocialService.Application.Clubs.SetClubRankingVisibility;
using SocialService.Application.Clubs.TransferClubOwnership;

namespace SocialService.API.Controllers;

[ApiController]
[Authorize]
[Route("api/social/clubs/{clubId:guid}")]
public sealed class ClubMembersController(ISender sender, IUserContext userContext) : ControllerBase
{
    private const string ActiveStatus = "Active";

    [HttpPost("members")]
    [ProducesResponseType(typeof(JoinClubResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(JoinClubResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Join(Guid clubId, CancellationToken cancellationToken)
    {
        Result<JoinClubResponse> result = await sender.Send(new JoinClubCommand(clubId, userContext.UserId), cancellationToken);

        return result.ToActionResult(joined => StatusCode(
            joined.Status == ActiveStatus ? StatusCodes.Status201Created : StatusCodes.Status202Accepted, joined));
    }

    [HttpDelete("members/me")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Leave(Guid clubId, CancellationToken cancellationToken) =>
        (await sender.Send(new LeaveClubCommand(clubId, userContext.UserId), cancellationToken)).ToActionResult();

    [HttpPut("members/me/ranking")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetRankingVisibility(Guid clubId, ClubRankingVisibilityRequest request, CancellationToken cancellationToken) =>
        (await sender.Send(new SetClubRankingVisibilityCommand(clubId, userContext.UserId, request.Visible), cancellationToken)).ToActionResult();

    [HttpGet("members")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResult<ClubMemberResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Members(Guid clubId, [FromQuery] PageQueryRequest request, CancellationToken cancellationToken) =>
        (await sender.Send(new ListClubMembersQuery(clubId, CurrentUserOrNull, request.ToPageRequest()), cancellationToken)).ToActionResult();

    [HttpDelete("members/{userId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Remove(Guid clubId, Guid userId, CancellationToken cancellationToken) =>
        (await sender.Send(new RemoveClubMemberCommand(clubId, userContext.UserId, userId), cancellationToken)).ToActionResult();

    [HttpPut("members/{userId:guid}/role")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChangeRole(Guid clubId, Guid userId, ClubRoleRequest request, CancellationToken cancellationToken) =>
        (await sender.Send(new ChangeClubMemberRoleCommand(clubId, userContext.UserId, userId, request.Role), cancellationToken)).ToActionResult();

    [HttpGet("requests")]
    [ProducesResponseType(typeof(PagedResult<ClubRequestResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Requests(Guid clubId, [FromQuery] PageQueryRequest request, CancellationToken cancellationToken) =>
        (await sender.Send(new ListClubRequestsQuery(clubId, userContext.UserId, request.ToPageRequest()), cancellationToken)).ToActionResult();

    [HttpPost("requests/{userId:guid}/accept")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Accept(Guid clubId, Guid userId, CancellationToken cancellationToken) =>
        (await sender.Send(new AcceptClubRequestCommand(clubId, userContext.UserId, userId), cancellationToken)).ToActionResult();

    [HttpPost("requests/{userId:guid}/reject")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Reject(Guid clubId, Guid userId, CancellationToken cancellationToken) =>
        (await sender.Send(new RejectClubRequestCommand(clubId, userContext.UserId, userId), cancellationToken)).ToActionResult();

    [HttpPost("transfer")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Transfer(Guid clubId, ClubUserRequest request, CancellationToken cancellationToken) =>
        (await sender.Send(new TransferClubOwnershipCommand(clubId, userContext.UserId, request.UserId), cancellationToken)).ToActionResult();

    [HttpPost("invitations")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Invite(Guid clubId, ClubUserRequest request, CancellationToken cancellationToken) =>
        (await sender.Send(new InviteToClubCommand(clubId, userContext.UserId, request.UserId), cancellationToken))
            .ToActionResult(() => StatusCode(StatusCodes.Status201Created));

    private Guid? CurrentUserOrNull => userContext.IsAuthenticated ? userContext.UserId : null;
}
