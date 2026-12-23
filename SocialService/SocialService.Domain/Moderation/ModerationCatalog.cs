namespace SocialService.Domain.Moderation;

public static class ModerationCatalog
{
    public static bool TryParse<TEnum>(string? value, out TEnum parsed)
        where TEnum : struct, Enum
    {
        parsed = default;

        return value is not null
            && Enum.GetNames<TEnum>().Contains(value, StringComparer.Ordinal)
            && Enum.TryParse(value, ignoreCase: false, out parsed);
    }

    public static bool IsDefined<TEnum>(string? value)
        where TEnum : struct, Enum =>
        TryParse<TEnum>(value, out _);

    public static TEnum Parse<TEnum>(string? value)
        where TEnum : struct, Enum =>
        TryParse(value, out TEnum parsed)
            ? parsed
            : throw new ArgumentException($"'{value}' is not a {typeof(TEnum).Name}.", nameof(value));
}
