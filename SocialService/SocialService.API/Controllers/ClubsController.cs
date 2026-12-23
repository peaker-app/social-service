using Common.API.Results;
using Common.Application.Abstractions;
using Common.Application.Pagination;
using Common.Domain.Results;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SocialService.API.Requests;
using SocialService.Application.Abstractions;
using SocialService.Application.Clubs;
using SocialService.Application.Clubs.DeleteClub;
using SocialService.Application.Clubs.GetClub;
using SocialService.Application.Clubs.GetMyClubs;
using SocialService.Application.Clubs.RemoveClubAvatar;
using SocialService.Application.Clubs.UploadClubAvatar;
using SocialService.Domain.Clubs;

namespace SocialService.API.Controllers;

[ApiController]
[Route("api/social/clubs")]
public sealed class ClubsController(ISender sender, IUserContext userContext) : ControllerBase
{
    [HttpPost]
    [Authorize]
    [ProducesResponseType(typeof(ClubDetailResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(ClubRequest request, CancellationToken cancellationToken)
    {
        Result<ClubDetailResponse> result = await sender.Send(request.ToCreateCommand(userContext.UserId), cancellationToken);

        return result.ToActionResult(club => StatusCode(StatusCodes.Status201Created, club));
    }

    [HttpPut("{clubId:guid}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(Guid clubId, ClubRequest request, CancellationToken cancellationToken)
    {
        Result result = await sender.Send(request.ToUpdateCommand(clubId, userContext.UserId), cancellationToken);

        return result.ToActionResult();
    }

    [HttpDelete("{clubId:guid}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid clubId, CancellationToken cancellationToken)
    {
        Result result = await sender.Send(new DeleteClubCommand(clubId, userContext.UserId), cancellationToken);

        return result.ToActionResult();
    }

    [HttpPost("{clubId:guid}/avatar")]
    [Authorize]
#pragma warning disable S5693
    [RequestSizeLimit(ClubAvatarConstraints.MaxRequestSizeBytes)]
#pragma warning restore S5693
    [ProducesResponseType(typeof(ClubAvatarResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UploadAvatar(Guid clubId, IFormFile file, CancellationToken cancellationToken)
    {
        if (file is null)
        {
            return BadRequest();
        }

        using MemoryStream stream = new();
        await file.CopyToAsync(stream, cancellationToken);
        Result<ClubAvatarResponse> result = await sender.Send(
            new UploadClubAvatarCommand(clubId, userContext.UserId, new ClubAvatarUpload(stream.ToArray(), file.ContentType, file.FileName)),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpDelete("{clubId:guid}/avatar")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveAvatar(Guid clubId, CancellationToken cancellationToken)
    {
        Result result = await sender.Send(new RemoveClubAvatarCommand(clubId, userContext.UserId), cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet("search")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResult<ClubCardResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Search([FromQuery] ClubSearchQueryRequest request, CancellationToken cancellationToken)
    {
        Result<PagedResult<ClubCardResponse>> result = await sender.Send(request.ToQuery(), cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet("mine")]
    [Authorize]
    [ProducesResponseType(typeof(MyClubsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Mine(CancellationToken cancellationToken)
    {
        Result<MyClubsResponse> result = await sender.Send(new GetMyClubsQuery(userContext.UserId), cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet("{slug}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ClubDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(string slug, CancellationToken cancellationToken)
    {
        Result<ClubDetailResponse> result = await sender.Send(new GetClubQuery(slug, CurrentUserOrNull), cancellationToken);

        return result.ToActionResult();
    }

    private Guid? CurrentUserOrNull => userContext.IsAuthenticated ? userContext.UserId : null;
}
