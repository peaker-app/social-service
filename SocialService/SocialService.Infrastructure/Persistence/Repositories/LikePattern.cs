namespace SocialService.Infrastructure.Persistence.Repositories;

internal static class LikePattern
{
    public const string EscapeCharacter = "\\";

    public static string Escape(string value) =>
        value.Replace(EscapeCharacter, EscapeCharacter + EscapeCharacter, StringComparison.Ordinal)
            .Replace("%", EscapeCharacter + "%", StringComparison.Ordinal)
            .Replace("_", EscapeCharacter + "_", StringComparison.Ordinal);
}
