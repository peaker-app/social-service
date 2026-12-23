using Common.API.Results;
using Common.Application.Abstractions;
using Common.Domain.Results;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SocialService.API.Requests;
using SocialService.Application.Moderation.FileReport;

namespace SocialService.API.Controllers;

[ApiController]
[Route("api/social/reports")]
[Authorize]
public sealed class ReportsController(ISender sender, IUserContext userContext) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(ReportFiledResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> File([FromBody] FileReportRequest request, CancellationToken cancellationToken)
    {
        Result<ReportFiledResponse> result = await sender.Send(request.ToCommand(userContext.UserId), cancellationToken);

        return result.ToActionResult(filed => Accepted(filed));
    }
}
