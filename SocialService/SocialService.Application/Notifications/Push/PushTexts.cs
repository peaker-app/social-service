using System.Reflection;
using System.Text.Json;
using SocialService.Application.Abstractions;

namespace SocialService.Application.Notifications.Push;

public static class PushTexts
{
    public const string DefaultLocale = "es";

    private const string ResourceName = "SocialService.Application.Notifications.Push.push-texts.json";

    private static readonly Lazy<Dictionary<string, IReadOnlyDictionary<string, string>>> Catalog = new(Load);

    public static PushMessage Compose(PushContent content, string locale, string token)
    {
        IReadOnlyDictionary<string, string> texts = TextsFor(locale);
        string body = texts[content.Type.ToString()]
            .Replace("{actor}", content.ActorName ?? texts["fallbackActor"], StringComparison.Ordinal)
            .Replace("{subject}", content.SubjectName ?? texts["fallbackSubject"], StringComparison.Ordinal);
        Dictionary<string, string> data = new()
        {
            ["path"] = content.Path,
            ["notificationId"] = content.NotificationId.ToString()
        };

        return new PushMessage(token, texts["title"], body, data);
    }

    public static string LanguageOf(string locale)
    {
        string language = locale.Split('-', '_')[0];

        return Catalog.Value.Keys.FirstOrDefault(key => key.Equals(language, StringComparison.OrdinalIgnoreCase)) ?? DefaultLocale;
    }

    private static IReadOnlyDictionary<string, string> TextsFor(string locale) => Catalog.Value[LanguageOf(locale)];

    private static Dictionary<string, IReadOnlyDictionary<string, string>> Load()
    {
        using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Missing embedded resource {ResourceName}.");

        return JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(stream)!
            .ToDictionary(entry => entry.Key, entry => (IReadOnlyDictionary<string, string>)entry.Value);
    }
}
