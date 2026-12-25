using Common.API.Results;
using Common.Application.Abstractions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SocialService.Application.Challenges;
using SocialService.Application.Challenges.JoinChallenge;
using SocialService.Application.Challenges.LeaveChallenge;
using SocialService.Application.Challenges.ListChallenges;

namespace SocialService.API.Controllers;

[ApiController]
[Route("api/social/challenges")]
public sealed class ChallengesController(ISender sender, IUserContext userContext) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<ChallengeResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken) =>
        (await sender.Send(new ListChallengesQuery(CurrentUserOrNull), cancellationToken)).ToActionResult();

    [HttpPost("{challengeId:guid}/participants")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Join(Guid challengeId, CancellationToken cancellationToken) =>
        (await sender.Send(new JoinChallengeCommand(challengeId, userContext.UserId), cancellationToken))
            .ToActionResult(() => StatusCode(StatusCodes.Status201Created));

    [HttpDelete("{challengeId:guid}/participants/me")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Leave(Guid challengeId, CancellationToken cancellationToken) =>
        (await sender.Send(new LeaveChallengeCommand(challengeId, userContext.UserId), cancellationToken)).ToActionResult();

    private Guid? CurrentUserOrNull => userContext.IsAuthenticated ? userContext.UserId : null;
}
