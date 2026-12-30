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
using SocialService.Application.Moderation.AssignReport;
using SocialService.Application.Moderation.DismissReport;
using SocialService.Application.Moderation.ListReports;

namespace SocialService.API.Controllers;

[ApiController]
[Route("api/admin/social/reports")]
[Authorize(Policy = AuthorizationExtensions.AdminPolicyName)]
public sealed class AdminReportsController(ISender sender, IUserContext userContext) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<ReportListItemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> List([FromQuery] ReportQueueRequest request, CancellationToken cancellationToken)
    {
        Result<PagedResult<ReportListItemResponse>> result = await sender.Send(request.ToQuery(), cancellationToken);

        return result.ToActionResult();
    }

    [HttpPost("{reportId:guid}/assign")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Assign(Guid reportId, CancellationToken cancellationToken)
    {
        Result result = await sender.Send(new AssignReportCommand(reportId, userContext.UserId), cancellationToken);

        return result.ToActionResult();
    }

    [HttpPost("{reportId:guid}/dismiss")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Dismiss(Guid reportId, CancellationToken cancellationToken)
    {
        Result result = await sender.Send(new DismissReportCommand(reportId, userContext.UserId), cancellationToken);

        return result.ToActionResult();
    }
}
