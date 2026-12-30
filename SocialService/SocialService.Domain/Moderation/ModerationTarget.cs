namespace SocialService.Domain.Moderation;

public sealed record ModerationTarget(ModerationTargetType Type, Guid Id, Guid? AscentId = null)
{
    public bool Matches(ModerationTargetType type, Guid id) => Type == type && Id == id;
}
