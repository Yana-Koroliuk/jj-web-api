using System.Text.RegularExpressions;

namespace JAM.Application.UserPatterns.Create.Patterns;

internal static class UserPatternTextNormalizer
{
    public const int TitleMaxLength = 200;
    public const int SummaryMaxLength = 2000;
    public const int CategoryMaxLength = 100;
    public const int ExcerptMaxLength = 1000;
    public const int PatternKeyMaxLength = 200;

    private static readonly Regex NonAlphaNumericRegex = new(@"[^\p{L}\p{N}\s]+", RegexOptions.Compiled);

    public static string Truncate(string value, int maxLength)
    {
        var trimmed = value.Trim();
        if (trimmed.Length <= maxLength)
        {
            return trimmed;
        }

        return trimmed[..maxLength].TrimEnd();
    }

    public static string? TruncateNullable(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return Truncate(value, maxLength);
    }

    public static string BuildPatternKey(string title)
    {
        var normalized = NonAlphaNumericRegex.Replace(title, " ");
        normalized = Regex.Replace(normalized.ReplaceLineEndings(" "), @"\s+", " ").Trim();
        normalized = normalized.ToLowerInvariant();

        if (normalized.Length <= PatternKeyMaxLength)
        {
            return normalized;
        }

        return normalized[..PatternKeyMaxLength].TrimEnd();
    }
}
