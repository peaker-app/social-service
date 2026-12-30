using Common.API.Results;
using Common.Application.Abstractions;
using Common.Domain.Results;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SocialService.API.Requests;
using SocialService.Application.Kudos.GetKudos;
using SocialService.Application.Kudos.GiveKudo;
using SocialService.Application.Kudos.RemoveKudo;

namespace SocialService.API.Controllers;

[ApiController]
[Route("api/social/ascents/{ascentId:guid}/kudos")]
public sealed class KudosController(ISender sender, IUserContext userContext) : ControllerBase
{
    [HttpPut]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Give(Guid ascentId, CancellationToken cancellationToken)
    {
        Result result = await sender.Send(new GiveKudoCommand(ascentId, userContext.UserId), cancellationToken);

        return result.ToActionResult();
    }

    [HttpDelete]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Remove(Guid ascentId, CancellationToken cancellationToken)
    {
        Result result = await sender.Send(new RemoveKudoCommand(ascentId, userContext.UserId), cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(KudosResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> List(
        Guid ascentId,
        [FromQuery] PageQueryRequest request,
        CancellationToken cancellationToken)
    {
        Result<KudosResponse> result = await sender.Send(
            new GetKudosQuery(ascentId, CurrentUserOrNull, request.ToPageRequest()), cancellationToken);

        return result.ToActionResult();
    }

    private Guid? CurrentUserOrNull => userContext.IsAuthenticated ? userContext.UserId : null;
}
