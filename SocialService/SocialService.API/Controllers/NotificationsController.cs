using Common.API.Results;
using Common.Application.Abstractions;
using Common.Domain.Results;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SocialService.API.Requests;
using SocialService.Application.Feed.GetFeed;
using SocialService.Application.Notifications.GetMyNotifications;

namespace SocialService.API.Controllers;

[ApiController]
[Route("api/social/notifications")]
[Authorize]
public sealed class NotificationsController(ISender sender, IUserContext userContext) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(CursorPage<NotificationResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> List([FromQuery] NotificationsQueryRequest request, CancellationToken cancellationToken)
    {
        Result<CursorPage<NotificationResponse>> result =
            await sender.Send(request.ToQuery(userContext.UserId), cancellationToken);

        return result.ToActionResult();
    }
}
