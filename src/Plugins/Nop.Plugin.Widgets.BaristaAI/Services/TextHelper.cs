using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace Nop.Plugin.Widgets.BaristaAI.Services;

/// <summary>
/// Text helpers for Arabic/English matching
/// </summary>
public static partial class TextHelper
{
    [GeneratedRegex("<[^>]+>")]
    private static partial Regex HtmlTagRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex SpacesRegex();

    [GeneratedRegex(@"[\u0617-\u061A\u064B-\u0652\u0670\u0640]")]
    private static partial Regex ArabicMarksRegex();

    [GeneratedRegex(@"[\u0600-\u06FF]")]
    private static partial Regex ArabicLetterRegex();

    /// <summary>
    /// Removes HTML tags and collapses white space
    /// </summary>
    public static string StripHtml(string html, int maxLength = 0)
    {
        if (string.IsNullOrWhiteSpace(html))
            return string.Empty;

        var text = html.Replace("<br", "\n<br", StringComparison.OrdinalIgnoreCase)
            .Replace("</p>", "</p>\n", StringComparison.OrdinalIgnoreCase)
            .Replace("</li>", "</li>\n", StringComparison.OrdinalIgnoreCase);
        foreach (var heading in new[] { "</h1>", "</h2>", "</h3>", "</h4>", "</h5>", "</h6>" })
            text = text.Replace(heading, heading + "\n", StringComparison.OrdinalIgnoreCase);
        text = WebUtility.HtmlDecode(HtmlTagRegex().Replace(text, " "));
        text = string.Join("\n", text.Split('\n').Select(line => SpacesRegex().Replace(line, " ").Trim()).Where(line => line.Length > 0));

        if (maxLength > 0 && text.Length > maxLength)
            text = text[..maxLength].TrimEnd() + "…";

        return text;
    }

    /// <summary>
    /// Gets a value indicating whether the text contains Arabic letters
    /// </summary>
    public static bool IsArabic(string text)
    {
        return !string.IsNullOrEmpty(text) && ArabicLetterRegex().IsMatch(text);
    }

    /// <summary>
    /// Normalizes Arabic and English text for keyword matching
    /// </summary>
    public static string Normalize(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        var sb = new StringBuilder(text.Length);
        foreach (var ch in ArabicMarksRegex().Replace(text, string.Empty).ToLowerInvariant())
        {
            sb.Append(ch switch
            {
                'أ' or 'إ' or 'آ' or 'ٱ' => 'ا',
                'ة' => 'ه',
                'ى' => 'ي',
                'ؤ' => 'و',
                'ئ' => 'ي',
                >= '٠' and <= '٩' => (char)('0' + (ch - '٠')),
                >= '۰' and <= '۹' => (char)('0' + (ch - '۰')),
                '٫' => '.',
                _ => char.IsLetterOrDigit(ch) || ch == '.' ? ch : ' '
            });
        }

        return SpacesRegex().Replace(sb.ToString(), " ").Trim();
    }

    /// <summary>
    /// Splits normalized text into tokens
    /// </summary>
    public static List<string> Tokenize(string normalizedText)
    {
        return normalizedText.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(token => token.Trim('.'))
            .Where(token => token.Length > 1)
            .ToList();
    }

    /// <summary>
    /// Tries to read a number from text (Arabic or Latin digits)
    /// </summary>
    public static bool TryParseNumber(string token, out decimal value)
    {
        return decimal.TryParse(token, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
    }
}
