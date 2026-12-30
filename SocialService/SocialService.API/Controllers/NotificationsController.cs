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
using SocialService.Application.Notifications.GetUnreadNotificationCount;
using SocialService.Application.Notifications.MarkNotificationRead;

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

    [HttpGet("unread-count")]
    [ProducesResponseType(typeof(UnreadNotificationCountResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> UnreadCount(CancellationToken cancellationToken) =>
        (await sender.Send(new GetUnreadNotificationCountQuery(userContext.UserId), cancellationToken)).ToActionResult();

    [HttpPost("read")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> MarkRead(MarkNotificationsReadRequest request, CancellationToken cancellationToken) =>
        (await sender.Send(request.ToCommand(userContext.UserId), cancellationToken)).ToActionResult();

    [HttpPost("{notificationId:guid}/read")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkOneRead(Guid notificationId, CancellationToken cancellationToken) =>
        (await sender.Send(new MarkNotificationReadCommand(userContext.UserId, notificationId), cancellationToken)).ToActionResult();
}
