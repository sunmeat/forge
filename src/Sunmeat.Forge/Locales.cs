using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Sunmeat.Forge;

internal sealed record Place(string City, string Region, string PostalCode);
internal sealed record LocaleData(string Tag, string Country, string Currency, bool FamilyFirst,
    string[] Given, string[] Family, Place[] Places, string[] Streets, string[] CompanyWords, string CompanySuffix,
    string[] Products, string[] Jobs, string[] Sentences, string NameSeparator, string AddressFormat,
    string PhoneMask, string TextSeparator, string[] Words, string[] Departments, string[] Industries)
{
    internal CompositeFormat AddressLayout { get; } = CompositeFormat.Parse(AddressFormat);
    internal string CountryCode { get; } = Tag[^2..];

    internal string FormatDate(DateOnly value, string format) => value.ToString(format, CultureInfo.GetCultureInfo(Tag));
}

internal static class Locales
{
    private const string Prefix = "Sunmeat.Forge.Data.Locales.";
    private const string Suffix = ".json";
    private static readonly Dictionary<string, Lazy<LocaleData>> Data = typeof(Locales).Assembly.GetManifestResourceNames()
        .Where(name => name.StartsWith(Prefix, StringComparison.Ordinal) && name.EndsWith(Suffix, StringComparison.Ordinal))
        .ToDictionary(name => name[Prefix.Length..^Suffix.Length], name => new Lazy<LocaleData>(() => Load(name)), StringComparer.OrdinalIgnoreCase);

    internal static IReadOnlyList<string> Tags { get; } = Array.AsReadOnly(Data.Keys.Order(StringComparer.Ordinal).ToArray());

    internal static LocaleData Get(string tag) => Data.TryGetValue(tag, out var locale) ? locale.Value :
        throw new ArgumentException("The locale is not bundled. Choose a tag from Forge.Locales.", nameof(tag));

    private static LocaleData Load(string name)
    {
        using var stream = typeof(Locales).Assembly.GetManifestResourceStream(name)!;
        return JsonSerializer.Deserialize<LocaleData>(stream)!;
    }
}
