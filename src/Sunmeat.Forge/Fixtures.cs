using System.Globalization;

namespace Sunmeat.Forge;

/// <summary>Small deterministic fixture collections for boundary and rejection tests.</summary>
public static partial class ForgeFixtures
{
    /// <summary>Returns domain-neutral integer boundary values.</summary>
    public static IReadOnlyList<int> Integers() => Array.AsReadOnly(new[] { int.MinValue, -1, 0, 1, int.MaxValue });
    /// <summary>Returns empty, whitespace and selected Unicode boundary strings.</summary>
    public static IReadOnlyList<string> Text() => Array.AsReadOnly(new[] { "", " ", "\t\r\n", "Київ", "e\u0301", "東京", "👩‍🔬", "a\u00a0b" });
    /// <summary>Returns malformed email fixture strings. All values use example domains or lack a deliverable host.</summary>
    public static IReadOnlyList<string> InvalidEmails() => Array.AsReadOnly(new[] { "", "not-an-email", "@example.test", "test@@example.test" });
    /// <summary>Returns dates outside the inclusive permitted range, where representable.</summary>
    public static IReadOnlyList<DateOnly> InvalidDates(DateOnly minimum, DateOnly maximum)
    {
        if (minimum > maximum) throw new ArgumentOutOfRangeException(nameof(maximum));
        var values = new List<DateOnly>();
        if (minimum > DateOnly.MinValue) values.Add(minimum.AddDays(-1));
        if (maximum < DateOnly.MaxValue) values.Add(maximum.AddDays(1));
        return values.AsReadOnly();
    }
    /// <summary>Mutates a bounded fixture string into a length violation containing only a fixture-safe character.</summary>
    public static string OversizedText(int maximumLength)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maximumLength);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(maximumLength, 1_000_000);
        return new string('x', maximumLength + 1);
    }
    /// <summary>Formats a deliberately out-of-range integer as invariant fixture text.</summary>
    public static string OutsideInt32() => (1L + int.MaxValue).ToString(CultureInfo.InvariantCulture);
}
