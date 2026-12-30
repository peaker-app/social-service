using Common.API.Results;
using Common.Application.Abstractions;
using Common.Application.Pagination;
using Common.Domain.Results;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SocialService.API.Requests;
using SocialService.Application.Comments;
using SocialService.Application.Comments.DeleteComment;
using SocialService.Application.Comments.GetComments;

namespace SocialService.API.Controllers;

[ApiController]
public sealed class CommentsController(ISender sender, IUserContext userContext) : ControllerBase
{
    [HttpGet("api/social/ascents/{ascentId:guid}/comments")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResult<CommentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> List(
        Guid ascentId,
        [FromQuery] PageQueryRequest request,
        CancellationToken cancellationToken)
    {
        Result<PagedResult<CommentResponse>> result = await sender.Send(
            new GetCommentsQuery(ascentId, CurrentUserOrNull, request.ToPageRequest()), cancellationToken);

        return result.ToActionResult();
    }

    [HttpPost("api/social/ascents/{ascentId:guid}/comments")]
    [Authorize]
    [ProducesResponseType(typeof(CommentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Add(Guid ascentId, CommentBodyRequest request, CancellationToken cancellationToken)
    {
        Result<CommentResponse> result =
            await sender.Send(request.ToAddCommand(ascentId, userContext.UserId), cancellationToken);

        return result.ToActionResult(comment => StatusCode(StatusCodes.Status201Created, comment));
    }

    [HttpPut("api/social/comments/{commentId:guid}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Edit(Guid commentId, CommentBodyRequest request, CancellationToken cancellationToken)
    {
        Result result = await sender.Send(request.ToEditCommand(commentId, userContext.UserId), cancellationToken);

        return result.ToActionResult();
    }

    [HttpDelete("api/social/comments/{commentId:guid}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid commentId, CancellationToken cancellationToken)
    {
        Result result = await sender.Send(new DeleteCommentCommand(commentId, userContext.UserId), cancellationToken);

        return result.ToActionResult();
    }

    private Guid? CurrentUserOrNull => userContext.IsAuthenticated ? userContext.UserId : null;
}
