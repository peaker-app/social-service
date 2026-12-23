namespace SocialService.Application.Moderation.SubmitNotice;

public static class NoticeLocales
{
    public static readonly IReadOnlySet<string> Supported = new HashSet<string>(StringComparer.Ordinal)
    {
        "es", "en", "fr", "zh", "ar"
    };
}
