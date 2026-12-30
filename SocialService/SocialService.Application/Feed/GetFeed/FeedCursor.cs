using System.Buffers.Text;
using System.Globalization;
using System.Text;

namespace SocialService.Application.Feed.GetFeed;

public sealed record FeedCursor(DateTime RegisteredAtUtc, Guid AscentId)
{
    private const char Separator = '|';

    public string Encode() =>
        Base64Url.EncodeToString(Encoding.UTF8.GetBytes(
            string.Create(CultureInfo.InvariantCulture, $"{RegisteredAtUtc:O}{Separator}{AscentId}")));

    public static bool TryParse(string encoded, out FeedCursor? cursor)
    {
        cursor = null;

        if (!Base64Url.IsValid(encoded))
        {
            return false;
        }

        string[] parts = Encoding.UTF8.GetString(Base64Url.DecodeFromChars(encoded)).Split(Separator);

        if (parts.Length != 2
            || !DateTime.TryParse(parts[0], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime registeredAt)
            || !Guid.TryParse(parts[1], out Guid ascentId))
        {
            return false;
        }

        cursor = new FeedCursor(DateTime.SpecifyKind(registeredAt.ToUniversalTime(), DateTimeKind.Utc), ascentId);
        return true;
    }
}
