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
using SocialService.Application.Challenges;
using SocialService.Application.Challenges.ListUserBadges;
using SocialService.Application.Follows.GetRelationshipSummary;
using SocialService.Application.Follows.ListFollowers;
using SocialService.Application.Follows.ListFollowing;

namespace SocialService.API.Controllers;

[ApiController]
[Route("api/social/users/{userId:guid}")]
[AllowAnonymous]
public sealed class SocialUsersController(ISender sender, IUserContext userContext) : ControllerBase
{
    [HttpGet("badges")]
    [ProducesResponseType(typeof(IReadOnlyList<BadgeResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListBadges(Guid userId, CancellationToken cancellationToken) =>
        (await sender.Send(new ListUserBadgesQuery(userId, CurrentUserOrNull), cancellationToken)).ToActionResult();

    [HttpGet("followers")]
    [ProducesResponseType(typeof(PagedResponse<FollowListItemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListFollowers(
        Guid userId,
        [FromQuery] PageQueryRequest request,
        CancellationToken cancellationToken)
    {
        Result<PagedResult<FollowListItemResponse>> result = await sender.Send(
            new ListFollowersQuery(userId, CurrentUserOrNull, request.ToPageRequest()), cancellationToken);

        return result.ToActionResult(paged => Ok(paged.ToPagedResponse()));
    }

    [HttpGet("following")]
    [ProducesResponseType(typeof(PagedResponse<FollowListItemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListFollowing(
        Guid userId,
        [FromQuery] PageQueryRequest request,
        CancellationToken cancellationToken)
    {
        Result<PagedResult<FollowListItemResponse>> result = await sender.Send(
            new ListFollowingQuery(userId, CurrentUserOrNull, request.ToPageRequest()), cancellationToken);

        return result.ToActionResult(paged => Ok(paged.ToPagedResponse()));
    }

    [HttpGet("summary")]
    [ProducesResponseType(typeof(RelationshipSummaryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSummary(Guid userId, CancellationToken cancellationToken)
    {
        Result<RelationshipSummaryResponse> result = await sender.Send(
            new GetRelationshipSummaryQuery(userId, CurrentUserOrNull), cancellationToken);

        return result.ToActionResult();
    }

    private Guid? CurrentUserOrNull => userContext.IsAuthenticated ? userContext.UserId : null;
}
