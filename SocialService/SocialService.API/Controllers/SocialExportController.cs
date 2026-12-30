using Common.API.Results;
using Common.Application.Abstractions;
using Common.Domain.Results;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SocialService.Application.Users.ExportMySocialData;

namespace SocialService.API.Controllers;

[ApiController]
[Route("api/social/me")]
public sealed class SocialExportController(ISender sender, IUserContext userContext) : ControllerBase
{
    [HttpGet("export")]
    [Authorize]
    [ProducesResponseType(typeof(SocialExportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ExportMine(CancellationToken cancellationToken)
    {
        Result<SocialExportResponse> result = await sender.Send(
            new ExportMySocialDataQuery(userContext.UserId), cancellationToken);

        return result.ToActionResult();
    }
}
