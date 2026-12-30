using Common.API.Results;
using Common.API.Security;
using Common.Application.Abstractions;
using Common.Application.Pagination;
using Common.Domain.Results;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SocialService.API.Requests;
using SocialService.Application.Moderation.HideContent;
using SocialService.Application.Moderation.ListModerationActions;
using SocialService.Application.Moderation.ModerateContent;
using SocialService.Application.Moderation.RestoreContent;

namespace SocialService.API.Controllers;

[ApiController]
[Route("api/admin/social/moderation")]
[Authorize(Policy = AuthorizationExtensions.AdminPolicyName)]
public sealed class AdminModerationController(ISender sender, IUserContext userContext) : ControllerBase
{
    [HttpPost("hide")]
    [ProducesResponseType(typeof(ModerationDecisionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Hide([FromBody] ModerateContentRequest request, CancellationToken cancellationToken)
    {
        Result<ModerationDecisionResponse> result = await sender.Send(
            new HideContentCommand(request.ToModerationRequest(), userContext.UserId), cancellationToken);

        return result.ToActionResult();
    }

    [HttpPost("restore")]
    [ProducesResponseType(typeof(ModerationDecisionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Restore([FromBody] ModerateContentRequest request, CancellationToken cancellationToken)
    {
        Result<ModerationDecisionResponse> result = await sender.Send(
            new RestoreContentCommand(request.ToModerationRequest(), userContext.UserId), cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet("actions")]
    [ProducesResponseType(typeof(PagedResult<ModerationActionListItemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ListActions([FromQuery] PageQueryRequest request, CancellationToken cancellationToken)
    {
        Result<PagedResult<ModerationActionListItemResponse>> result =
            await sender.Send(new ListModerationActionsQuery(request.ToPageRequest()), cancellationToken);

        return result.ToActionResult();
    }
}
