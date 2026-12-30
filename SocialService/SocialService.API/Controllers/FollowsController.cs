using Common.API.Responses;
using Common.API.Results;
using Common.Application.Abstractions;
using Common.Application.Pagination;
using Common.Domain.Results;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SocialService.API.Requests;
using SocialService.Application.Follows.AcceptFollowRequest;
using SocialService.Application.Follows.FollowUser;
using SocialService.Application.Follows.ListFollowers;
using SocialService.Application.Follows.ListFollowRequests;
using SocialService.Application.Follows.ListSentFollowRequests;
using SocialService.Application.Follows.RejectFollowRequest;
using SocialService.Application.Follows.RemoveFollower;
using SocialService.Application.Follows.UnfollowUser;

namespace SocialService.API.Controllers;

[ApiController]
[Route("api/social")]
[Authorize]
public sealed class FollowsController(ISender sender, IUserContext userContext) : ControllerBase
{
    [HttpPost("follows")]
    [ProducesResponseType(typeof(FollowResultResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(FollowResultResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Follow(FollowUserRequest request, CancellationToken cancellationToken)
    {
        Result<FollowResultResponse> result = await sender.Send(request.ToCommand(userContext.UserId), cancellationToken);

        return result.ToActionResult(follow => follow.Status == FollowResultResponse.Following
            ? StatusCode(StatusCodes.Status201Created, follow)
            : Accepted(follow));
    }

    [HttpDelete("follows/{userId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Unfollow(Guid userId, CancellationToken cancellationToken)
    {
        Result result = await sender.Send(new UnfollowUserCommand(userContext.UserId, userId), cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet("follow-requests")]
    [ProducesResponseType(typeof(PagedResponse<FollowListItemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ListRequests([FromQuery] PageQueryRequest request, CancellationToken cancellationToken)
    {
        Result<PagedResult<FollowListItemResponse>> result = await sender.Send(
            new ListFollowRequestsQuery(userContext.UserId, request.ToPageRequest()), cancellationToken);

        return result.ToActionResult(paged => Ok(paged.ToPagedResponse()));
    }

    [HttpGet("follow-requests/sent")]
    [ProducesResponseType(typeof(PagedResponse<FollowListItemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ListSentRequests([FromQuery] PageQueryRequest request, CancellationToken cancellationToken)
    {
        Result<PagedResult<FollowListItemResponse>> result = await sender.Send(
            new ListSentFollowRequestsQuery(userContext.UserId, request.ToPageRequest()), cancellationToken);

        return result.ToActionResult(paged => Ok(paged.ToPagedResponse()));
    }

    [HttpPost("follow-requests/{requesterId:guid}/accept")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AcceptRequest(Guid requesterId, CancellationToken cancellationToken)
    {
        Result result = await sender.Send(
            new AcceptFollowRequestCommand(userContext.UserId, requesterId), cancellationToken);

        return result.ToActionResult();
    }

    [HttpPost("follow-requests/{requesterId:guid}/reject")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RejectRequest(Guid requesterId, CancellationToken cancellationToken)
    {
        Result result = await sender.Send(
            new RejectFollowRequestCommand(userContext.UserId, requesterId), cancellationToken);

        return result.ToActionResult();
    }

    [HttpDelete("followers/{userId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveFollower(Guid userId, CancellationToken cancellationToken)
    {
        Result result = await sender.Send(new RemoveFollowerCommand(userContext.UserId, userId), cancellationToken);

        return result.ToActionResult();
    }
}
