using System.Globalization;
using System.Text.Json;

namespace Sunmeat.Forge.Tests;

public sealed class LocaleCatalogTests
{
    private static readonly string[] BundledTags =
    [
        "ar-SA", "cs-CZ", "de-DE", "el-GR", "en-AU", "en-CA", "en-GB", "en-US", "es-ES", "es-MX",
        "fi-FI", "fr-FR", "he-IL", "hi-IN", "it-IT", "ja-JP", "ko-KR", "nl-NL", "pl-PL", "pt-BR",
        "pt-PT", "ro-RO", "sk-SK", "sv-SE", "tr-TR", "uk-UA", "zh-CN", "zh-TW"
    ];

    [Fact]
    public void EmbeddedCatalogContainsExpandedUniqueVocabularyForAllLocales()
    {
        Assert.Equal(BundledTags, Forge.Locales);
        foreach (var tag in BundledTags)
        {
            using var stream = typeof(Forge).Assembly.GetManifestResourceStream($"Sunmeat.Forge.Data.Locales.{tag}.json");
            Assert.NotNull(stream);
            using var document = JsonDocument.Parse(stream);
            var locale = document.RootElement;
            Assert.Equal(tag, locale.GetProperty("Tag").GetString());
            Assert.Equal(tag, Forge.Create(tag.ToLowerInvariant()).Options.Locale);
            var ukrainian = tag == "uk-UA";
            var original = tag is "de-DE" or "en-GB" or "en-US" or "es-ES" or "fr-FR" or "it-IT" or "ja-JP" or "pl-PL" or "pt-BR" or "uk-UA";
            Check("Given", ukrainian ? 317 : original ? 248 : 36);
            Check("Family", ukrainian ? 388 : original ? 219 : 36);
            Check("Streets", ukrainian ? 140 : original ? 126 : 12);
            Check("CompanyWords", ukrainian ? 73 : original ? 56 : 10);
            Check("Products", ukrainian ? 107 : original ? 81 : 12);
            Check("Jobs", ukrainian ? 105 : original ? 73 : 12);
            Check("Sentences", ukrainian ? 524 : original ? 511 : 12);
            Check("Words", original ? 23 : 18);
            Check("Departments", ukrainian ? 12 : 8);
            Check("Industries", ukrainian ? 12 : 8);
            var places = locale.GetProperty("Places").EnumerateArray().ToArray();
            Assert.True(places.Length >= (ukrainian ? 70 : original ? 32 : 16), tag);
            Assert.Equal(places.Length, places.Select(x => (x.GetProperty("City").GetString(), x.GetProperty("Region").GetString())).Distinct().Count());
            Assert.All(places, place =>
            {
                Assert.False(string.IsNullOrWhiteSpace(place.GetProperty("City").GetString()));
                Assert.False(string.IsNullOrWhiteSpace(place.GetProperty("Region").GetString()));
                Assert.False(string.IsNullOrWhiteSpace(place.GetProperty("PostalCode").GetString()));
            });

            var forge = Forge.Create(42, tag);
            var person = forge.Person();
            Assert.Equal(person, Forge.Create(42, tag).Person());
            Assert.Equal(tag[^2..], forge.CountryCode());
            Assert.Equal(tag[^2..], forge.Sample(row => row.CountryCode()));
            var date = new DateOnly(2025, 4, 23);
            Assert.Equal(date.ToString("d", CultureInfo.GetCultureInfo(tag)), forge.FormatDate(date));
            Assert.Contains(places, place => person.Address.City == place.GetProperty("City").GetString()
                && person.Address.Region == place.GetProperty("Region").GetString()
                && person.Address.PostalCode == place.GetProperty("PostalCode").GetString());
            Contains("Words", forge.Word());
            var business = forge.Generate<Business>();
            Contains("Departments", business.Department);
            Contains("Industries", business.Industry);
            Assert.Equal(locale.GetProperty("CompanySuffix").GetString(), business.CompanySuffix);
            Assert.Equal(business.CompanySuffix, Forge.CompanySuffix(tag));

            void Contains(string field, string value) =>
                Assert.Contains(locale.GetProperty(field).EnumerateArray(), entry => entry.GetString() == value);

            void Check(string field, int minimum)
            {
                var values = locale.GetProperty(field).EnumerateArray().Select(x => x.GetString()).ToArray();
                Assert.True(values.Length >= minimum, $"{tag}: {field}");
                Assert.All(values, value => Assert.False(string.IsNullOrWhiteSpace(value)));
                Assert.Equal(values.Length, values.Distinct(StringComparer.Ordinal).Count());
            }
        }
    }

    private sealed record Business(string Department, string Industry, string CompanySuffix);
}
