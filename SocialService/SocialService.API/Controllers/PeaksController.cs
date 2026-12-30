using Common.API.Results;
using Common.Application.Abstractions;
using Common.Application.Pagination;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SocialService.API.Requests;
using SocialService.Application.Peaks;
using SocialService.Application.Peaks.ListFollowedClimbers;

namespace SocialService.API.Controllers;

[ApiController]
[Route("api/social/peaks/{peakId:guid}")]
[Authorize]
public sealed class PeaksController(ISender sender, IUserContext userContext) : ControllerBase
{
    [HttpGet("followed-climbers")]
    [ProducesResponseType(typeof(PagedResult<FollowedClimberResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> FollowedClimbers(
        Guid peakId,
        [FromQuery] PageQueryRequest request,
        CancellationToken cancellationToken) =>
        (await sender.Send(new ListFollowedClimbersQuery(peakId, userContext.UserId, request.ToPageRequest()), cancellationToken))
            .ToActionResult();
}
