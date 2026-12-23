namespace SocialService.Application.Moderation.ModerateContent;

public interface IModerationCommand
{
    ModerationRequest Request { get; }

    Guid ActorId { get; }
}
