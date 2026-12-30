using Common.API.Responses;
using Common.API.Results;
using Common.Application.Abstractions;
using Common.Application.Pagination;
using Common.Domain.Results;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SocialService.API.Requests;
using SocialService.Application.Blocks.BlockUser;
using SocialService.Application.Blocks.ListBlocks;
using SocialService.Application.Blocks.UnblockUser;

namespace SocialService.API.Controllers;

[ApiController]
[Route("api/social/blocks")]
[Authorize]
public sealed class BlocksController(ISender sender, IUserContext userContext) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(BlockResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Block(BlockUserRequest request, CancellationToken cancellationToken)
    {
        Result<BlockResponse> result = await sender.Send(request.ToCommand(userContext.UserId), cancellationToken);

        return result.ToActionResult(block => StatusCode(StatusCodes.Status201Created, block));
    }

    [HttpDelete("{userId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Unblock(Guid userId, CancellationToken cancellationToken)
    {
        Result result = await sender.Send(new UnblockUserCommand(userContext.UserId, userId), cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<BlockListItemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> List([FromQuery] PageQueryRequest request, CancellationToken cancellationToken)
    {
        Result<PagedResult<BlockListItemResponse>> result = await sender.Send(
            new ListBlocksQuery(userContext.UserId, request.ToPageRequest()), cancellationToken);

        return result.ToActionResult(paged => Ok(paged.ToPagedResponse()));
    }
}
