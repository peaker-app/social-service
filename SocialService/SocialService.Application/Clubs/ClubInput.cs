using SocialService.Domain.Clubs;
using SocialService.Domain.Common;

namespace SocialService.Application.Clubs;

public sealed record ClubInput(string? Name, string? Slug, string? Description, string? Visibility, string? JoinPolicy)
{
    public ClubDraft ToDraft() =>
        new(Name, Slug, Description, EnumCatalog.Parse<ClubVisibility>(Visibility), EnumCatalog.Parse<ClubJoinPolicy>(JoinPolicy));
}
