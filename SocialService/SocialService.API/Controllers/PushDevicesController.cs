using Common.API.Results;
using Common.Application.Abstractions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SocialService.API.Requests;
using SocialService.Application.PushDevices.UnregisterPushDevice;

namespace SocialService.API.Controllers;

[ApiController]
[Route("api/social/me/push-devices/{installationId:guid}")]
[Authorize]
public sealed class PushDevicesController(ISender sender, IUserContext userContext) : ControllerBase
{
    [HttpPut]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Register(Guid installationId, PushDeviceRequest request, CancellationToken cancellationToken) =>
        (await sender.Send(request.ToCommand(installationId, userContext.UserId), cancellationToken)).ToActionResult();

    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Unregister(Guid installationId, CancellationToken cancellationToken) =>
        (await sender.Send(new UnregisterPushDeviceCommand(installationId, userContext.UserId), cancellationToken)).ToActionResult();
}
