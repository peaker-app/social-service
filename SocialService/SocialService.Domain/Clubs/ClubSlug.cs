using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace SocialService.Domain.Clubs;

public static partial class ClubSlug
{
    public const int MinLength = 3;

    public const int MaxLength = 80;

    private static readonly HashSet<string> Reserved = new(StringComparer.Ordinal) { "search", "mine", "new" };

    public static bool IsValid(string slug) =>
        slug.Length is >= MinLength and <= MaxLength && Pattern().IsMatch(slug) && !Reserved.Contains(slug);

    public static string Derive(string name, Guid clubId)
    {
        string slug = Collapse(Fold(name));

        if (slug.Length > MaxLength)
        {
            slug = slug[..MaxLength].TrimEnd('-');
        }

        return IsValid(slug) ? slug : $"club-{clubId:N}"[..13];
    }

    private static string Fold(string value)
    {
        StringBuilder folded = new(value.Length);

        foreach (char character in value.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                folded.Append(char.ToLowerInvariant(character));
            }
        }

        return folded.ToString();
    }

    private static string Collapse(string value) => NonAlphanumeric().Replace(value, "-").Trim('-');

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex Pattern();

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonAlphanumeric();
}
