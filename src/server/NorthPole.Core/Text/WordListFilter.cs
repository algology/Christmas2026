using System.Globalization;
using System.Text;

namespace NorthPole.Core.Text;

/// <summary>
/// Simple admin-editable blocked-word check. Matches whole words (letters/digits) after
/// lower-casing, so "ass" hits "Ass!" but not "class". Empty lists never block.
/// </summary>
public static class WordListFilter
{
    /// <summary>True when <paramref name="text"/> contains any blocked word as a whole word.</summary>
    public static bool ContainsBlocked(string? text, IEnumerable<string>? blockedWords)
    {
        if (string.IsNullOrWhiteSpace(text) || blockedWords is null) return false;
        HashSet<string>? set = null;
        foreach (var raw in blockedWords)
        {
            var w = NormalizeWord(raw);
            if (w.Length == 0) continue;
            set ??= new HashSet<string>(StringComparer.Ordinal);
            set.Add(w);
        }
        if (set is null || set.Count == 0) return false;

        foreach (var token in Tokens(text))
            if (set.Contains(token)) return true;
        return false;
    }

    /// <summary>Normalises a list from admin input (one word per line, or comma-separated).</summary>
    public static List<string> ParseList(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return [];
        return raw
            .Split(['\r', '\n', ',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(NormalizeWord)
            .Where(w => w.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .Take(500)
            .ToList();
    }

    private static string NormalizeWord(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return "";
        var sb = new StringBuilder(s.Length);
        foreach (var c in s.Trim().Normalize(NormalizationForm.FormKC))
        {
            if (char.IsLetterOrDigit(c)) sb.Append(char.ToLower(c, CultureInfo.InvariantCulture));
        }
        var w = sb.ToString();
        return w.Length is < 2 or > 32 ? "" : w;
    }

    private static IEnumerable<string> Tokens(string text)
    {
        var sb = new StringBuilder();
        foreach (var c in text.Normalize(NormalizationForm.FormKC))
        {
            if (char.IsLetterOrDigit(c))
            {
                sb.Append(char.ToLower(c, CultureInfo.InvariantCulture));
            }
            else if (sb.Length > 0)
            {
                yield return sb.ToString();
                sb.Clear();
            }
        }
        if (sb.Length > 0) yield return sb.ToString();
    }
}
