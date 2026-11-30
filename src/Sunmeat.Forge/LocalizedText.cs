using System.Globalization;
using System.Text;

namespace Sunmeat.Forge;

public static partial class Forge
{
    /// <summary>Samples one word from the default or specified locale's vocabulary.</summary>
    public static string Word(string? locale = null) => (locale is null ? Shared : Create(locale)).Word();
    /// <summary>Joins a bounded number of sampled words using local spacing.</summary>
    public static string Words(int count, string? locale = null) => (locale is null ? Shared : Create(locale)).Words(count);
    /// <summary>Joins a bounded number of localized fixture sentences.</summary>
    public static string Sentences(int count, string? locale = null) => (locale is null ? Shared : Create(locale)).Sentences(count);
    /// <summary>Generates a localized four-sentence paragraph.</summary>
    public static string Paragraph(string? locale = null) => (locale is null ? Shared : Create(locale)).Paragraph();
    /// <summary>Joins localized paragraphs with blank lines.</summary>
    public static string Paragraphs(int count, string? locale = null) => (locale is null ? Shared : Create(locale)).Paragraphs(count);
    /// <summary>Generates localized text with the specified number of Unicode text elements.</summary>
    public static string Text(int length, string? locale = null) => (locale is null ? Shared : Create(locale)).Text(length);
    /// <summary>Generates localized text within inclusive bounds measured in Unicode text elements.</summary>
    public static string Text(int minLength, int maxLength, string? locale = null) =>
        (locale is null ? Shared : Create(locale)).Text(minLength, maxLength);
    /// <summary>Returns the conventional Latin placeholder sentence.</summary>
    public static string LoremIpsum() =>
        "Lorem ipsum dolor sit amet, consectetur adipiscing elit, sed do eiusmod tempor incididunt ut labore et dolore magna aliqua.";
}

public sealed partial class ForgeGenerator
{
    /// <summary>Samples one word from the current locale.</summary>
    public string Word() => Sample(row => row.Word());
    /// <summary>Joins a bounded number of sampled words using local spacing.</summary>
    public string Words(int count) => Sample(row => row.Words(count));
    /// <summary>Joins a bounded number of localized fixture sentences.</summary>
    public string Sentences(int count) => Sample(row => row.Sentences(count));
    /// <summary>Generates a localized four-sentence paragraph.</summary>
    public string Paragraph() => Sample(row => row.Paragraph());
    /// <summary>Joins localized paragraphs with blank lines.</summary>
    public string Paragraphs(int count) => Sample(row => row.Paragraphs(count));
    /// <summary>Generates localized text with the specified number of Unicode text elements.</summary>
    public string Text(int length) => Sample(row => row.Text(length));
    /// <summary>Generates localized text within inclusive bounds measured in Unicode text elements.</summary>
    public string Text(int minLength, int maxLength) => Sample(row => row.Text(minLength, maxLength));
}

public sealed partial class ForgeContext
{
    private const int MaxTextItems = 10_000;
    private const int SentencesPerParagraph = 4;
    private const int MaxTextLength = 100_000;

    /// <summary>Samples one word from the current locale.</summary>
    public string Word() => Pick(locale.Words);
    /// <summary>Joins up to 10,000 sampled words using local spacing.</summary>
    public string Words(int count) => JoinText(count, MaxTextItems, locale.TextSeparator, Word);
    /// <summary>Joins up to 10,000 localized fixture sentences.</summary>
    public string Sentences(int count) => JoinText(count, MaxTextItems, locale.TextSeparator, Sentence);
    /// <summary>Generates a localized four-sentence paragraph.</summary>
    public string Paragraph() => Sentences(SentencesPerParagraph);
    /// <summary>Joins up to 2,500 localized paragraphs with blank lines.</summary>
    public string Paragraphs(int count) => JoinText(count, MaxTextItems / SentencesPerParagraph, "\n\n", Paragraph);
    /// <summary>Generates localized text with the specified number of Unicode text elements.</summary>
    public string Text(int length)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(length);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(length, MaxTextLength);
        var text = new StringBuilder(length);
        var remaining = length;
        while (remaining > 0)
        {
            var sentence = Sentence();
            var chunk = text.Length == 0 ? sentence : locale.TextSeparator + sentence;
            var offsets = StringInfo.ParseCombiningCharacters(chunk);
            if (offsets.Length > remaining)
            {
                text.Append(chunk.AsSpan(0, offsets[remaining]));
                break;
            }
            text.Append(chunk);
            remaining -= offsets.Length;
        }
        return text.ToString();
    }

    /// <summary>Generates localized text within inclusive bounds measured in Unicode text elements.</summary>
    public string Text(int minLength, int maxLength)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(minLength);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxLength, minLength);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(maxLength, MaxTextLength);
        return Text(Int(minLength, maxLength));
    }

    private static string JoinText(int count, int maximum, string separator, Func<string> sample)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(count, maximum);
        var text = new StringBuilder();
        for (var i = 0; i < count; i++)
        {
            if (i > 0) text.Append(separator);
            text.Append(sample());
        }
        return text.ToString();
    }
}
