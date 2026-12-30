using SocialService.Domain.Moderation;

namespace SocialService.Application.Moderation.ModerateContent;

internal sealed record ModeratedContent(ModerationTarget Target, Guid OwnerId, IModeratable? Subject)
{
    public void Apply(ModerationActionType action)
    {
        if (action is ModerationActionType.Hide)
        {
            Subject?.Hide();
            return;
        }

        Subject?.Restore();
    }
}
