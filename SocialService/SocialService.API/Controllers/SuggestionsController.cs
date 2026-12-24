using Common.API.Results;
using Common.Application.Abstractions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SocialService.API.Requests;
using SocialService.Application.Suggestions;
using SocialService.Application.Suggestions.DismissSuggestion;

namespace SocialService.API.Controllers;

[ApiController]
[Route("api/social/suggestions")]
[Authorize]
public sealed class SuggestionsController(ISender sender, IUserContext userContext) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<SuggestionResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> List([FromQuery] SuggestionsQueryRequest request, CancellationToken cancellationToken) =>
        (await sender.Send(request.ToQuery(userContext.UserId), cancellationToken)).ToActionResult();

    [HttpPost("{userId:guid}/dismiss")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Dismiss(Guid userId, CancellationToken cancellationToken) =>
        (await sender.Send(new DismissSuggestionCommand(userContext.UserId, userId), cancellationToken)).ToActionResult();
}
