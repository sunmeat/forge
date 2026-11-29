using System.Text.Json;

namespace Sunmeat.Forge;

internal sealed record Place(string City, string Region, string PostalCode);
internal sealed record LocaleData(string Tag, string Country, string Currency, string DialCode, bool FamilyFirst,
    string[] Given, string[] Family, Place[] Places, string[] Streets, string[] CompanyWords, string CompanySuffix,
    string[] Products, string[] Jobs, string[] Sentences);

internal static class Locales
{
    private static readonly Lazy<Dictionary<string, LocaleData>> Data = new(Load);
    internal static LocaleData Get(string tag) => Data.Value.TryGetValue(tag, out var locale) ? locale :
        throw new ArgumentException("The locale is not bundled. Choose a tag from Forge.Locales.", nameof(tag));
    internal static IReadOnlyList<string> Tags => Array.AsReadOnly(Data.Value.Keys.Order(StringComparer.Ordinal).ToArray());

    private static Dictionary<string, LocaleData> Load()
    {
        using var stream = typeof(Locales).Assembly.GetManifestResourceStream("Sunmeat.Forge.Data.locales.json")!;
        return JsonSerializer.Deserialize<LocaleData[]>(stream)!.ToDictionary(x => x.Tag, StringComparer.OrdinalIgnoreCase);
    }
}
