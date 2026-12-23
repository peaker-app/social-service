namespace SocialService.Domain.Moderation;

public interface IModeratable
{
    void Hide();

    void Restore();
}
