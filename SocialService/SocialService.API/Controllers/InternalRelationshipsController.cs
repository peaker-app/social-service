using Common.API.Results;
using Common.Domain.Results;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SocialService.Application.Follows.GetRelationship;

namespace SocialService.API.Controllers;

[ApiController]
[Route("internal/relationships")]
[AllowAnonymous]
[ApiExplorerSettings(IgnoreApi = true)]
public sealed class InternalRelationshipsController(ISender sender) : ControllerBase
{
    [HttpGet("{viewerId:guid}/{ownerId:guid}")]
    [ProducesResponseType(typeof(RelationshipResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRelationship(Guid viewerId, Guid ownerId, CancellationToken cancellationToken)
    {
        Result<RelationshipResponse> result = await sender.Send(
            new GetRelationshipQuery(viewerId, ownerId), cancellationToken);

        return result.ToActionResult();
    }
}
