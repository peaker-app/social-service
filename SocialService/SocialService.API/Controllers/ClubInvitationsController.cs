using Common.API.Results;
using Common.Application.Abstractions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SocialService.Application.Clubs;
using SocialService.Application.Clubs.AcceptClubInvitation;
using SocialService.Application.Clubs.DeclineClubInvitation;
using SocialService.Application.Clubs.ListMyClubInvitations;

namespace SocialService.API.Controllers;

[ApiController]
[Authorize]
[Route("api/social/club-invitations")]
public sealed class ClubInvitationsController(ISender sender, IUserContext userContext) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ClubInvitationResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken) =>
        (await sender.Send(new ListMyClubInvitationsQuery(userContext.UserId), cancellationToken)).ToActionResult();

    [HttpPost("{clubId:guid}/accept")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Accept(Guid clubId, CancellationToken cancellationToken) =>
        (await sender.Send(new AcceptClubInvitationCommand(clubId, userContext.UserId), cancellationToken)).ToActionResult();

    [HttpPost("{clubId:guid}/decline")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Decline(Guid clubId, CancellationToken cancellationToken) =>
        (await sender.Send(new DeclineClubInvitationCommand(clubId, userContext.UserId), cancellationToken)).ToActionResult();
}
