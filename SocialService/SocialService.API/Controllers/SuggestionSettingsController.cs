using Common.API.Results;
using Common.Application.Abstractions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SocialService.API.Requests;
using SocialService.Application.Suggestions;
using SocialService.Application.Suggestions.GetSuggestionSettings;

namespace SocialService.API.Controllers;

[ApiController]
[Route("api/social/me/suggestion-settings")]
[Authorize]
public sealed class SuggestionSettingsController(ISender sender, IUserContext userContext) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(SuggestionSettingsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken) =>
        (await sender.Send(new GetSuggestionSettingsQuery(userContext.UserId), cancellationToken)).ToActionResult();

    [HttpPut]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Update(SuggestionSettingsRequest request, CancellationToken cancellationToken) =>
        (await sender.Send(request.ToCommand(userContext.UserId), cancellationToken)).ToActionResult();
}
