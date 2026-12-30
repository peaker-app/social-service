using SocialService.Application.Clubs;
using SocialService.Application.Clubs.CreateClub;
using SocialService.Application.Clubs.UpdateClub;

namespace SocialService.API.Requests;

public sealed record ClubRequest(string? Name, string? Slug, string? Description, string? Visibility, string? JoinPolicy)
{
    public CreateClubCommand ToCreateCommand(Guid creatorId) => new(creatorId, ToInput());

    public UpdateClubCommand ToUpdateCommand(Guid clubId, Guid editorId) => new(clubId, editorId, ToInput());

    private ClubInput ToInput() => new(Name, Slug, Description, Visibility, JoinPolicy);
}
