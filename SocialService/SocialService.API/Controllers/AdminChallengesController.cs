using Common.API.Results;
using Common.API.Security;
using Common.Application.Abstractions;
using Common.Application.Pagination;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SocialService.API.Requests;
using SocialService.Application.Challenges;
using SocialService.Application.Challenges.ListAdminChallenges;
using SocialService.Application.Challenges.WithdrawChallenge;

namespace SocialService.API.Controllers;

[ApiController]
[Route("api/admin/social/challenges")]
[Authorize(Policy = AuthorizationExtensions.AdminPolicyName)]
public sealed class AdminChallengesController(ISender sender, IUserContext userContext) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<AdminChallengeResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> List([FromQuery] PageQueryRequest request, CancellationToken cancellationToken) =>
        (await sender.Send(new ListAdminChallengesQuery(request.ToPageRequest()), cancellationToken)).ToActionResult();

    [HttpPost]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Publish([FromBody] PublishChallengeRequest request, CancellationToken cancellationToken) =>
        (await sender.Send(request.ToCommand(userContext.UserId), cancellationToken))
            .ToActionResult(id => StatusCode(StatusCodes.Status201Created, id));

    [HttpPut("{challengeId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Amend(Guid challengeId, [FromBody] AmendChallengeRequest request, CancellationToken cancellationToken) =>
        (await sender.Send(request.ToCommand(challengeId), cancellationToken)).ToActionResult();

    [HttpDelete("{challengeId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Withdraw(Guid challengeId, CancellationToken cancellationToken) =>
        (await sender.Send(new WithdrawChallengeCommand(challengeId), cancellationToken)).ToActionResult();
}
