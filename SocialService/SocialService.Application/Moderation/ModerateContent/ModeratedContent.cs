using SocialService.Domain.FeedAscents;
using SocialService.Domain.Moderation;
using SocialService.Domain.Profiles;

namespace SocialService.Application.Moderation.ModerateContent;

internal sealed record ModeratedContent(ModerationTarget Target, Guid OwnerId, FeedAscent? Ascent, SocialProfile? Profile)
{
    public void Apply(ModerationActionType action)
    {
        if (action is ModerationActionType.Hide)
        {
            Ascent?.Hide();
            Profile?.Hide();
            return;
        }

        Ascent?.Restore();
        Profile?.Restore();
    }
}
