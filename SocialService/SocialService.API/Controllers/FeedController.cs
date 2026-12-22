using Common.API.Results;
using Common.Application.Abstractions;
using Common.Domain.Results;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SocialService.API.Requests;
using SocialService.Application.Feed.GetFeed;

namespace SocialService.API.Controllers;

[ApiController]
[Route("api/social/feed")]
[Authorize]
public sealed class FeedController(ISender sender, IUserContext userContext) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(CursorPage<FeedItemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Get([FromQuery] FeedQueryRequest request, CancellationToken cancellationToken)
    {
        Result<CursorPage<FeedItemResponse>> result =
            await sender.Send(request.ToQuery(userContext.UserId), cancellationToken);

        return result.ToActionResult();
    }
}
