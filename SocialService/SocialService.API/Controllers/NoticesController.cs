using Common.API.Results;
using Common.Domain.Results;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SocialService.API.Requests;
using SocialService.Application.Moderation.SubmitNotice;

namespace SocialService.API.Controllers;

[ApiController]
[Route("api/social/notices")]
[AllowAnonymous]
public sealed class NoticesController(ISender sender) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(NoticeReceivedResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Submit([FromBody] SubmitNoticeRequest request, CancellationToken cancellationToken)
    {
        Result<NoticeReceivedResponse> result = await sender.Send(request.ToCommand(), cancellationToken);

        return result.ToActionResult(received => Accepted(received));
    }
}
