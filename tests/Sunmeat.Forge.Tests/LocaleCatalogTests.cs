using System.Text.Json;

namespace Sunmeat.Forge.Tests;

public sealed class LocaleCatalogTests
{
    [Fact]
    public void EmbeddedCatalogContainsExpandedUniqueVocabularyForAllLocales()
    {
        using var stream = typeof(Forge).Assembly.GetManifestResourceStream("Sunmeat.Forge.Data.locales.json");
        Assert.NotNull(stream);
        using var document = JsonDocument.Parse(stream);
        var locales = document.RootElement.EnumerateArray().ToArray();
        Assert.Equal(10, locales.Length);
        Assert.Equal(10, locales.Select(x => x.GetProperty("Tag").GetString()).Distinct().Count());
        foreach (var locale in locales)
        {
            var tag = locale.GetProperty("Tag").GetString();
            var ukrainian = tag == "uk-UA";
            Check("Given", ukrainian ? 108 : 60);
            Check("Family", ukrainian ? 108 : 55);
            Check("Streets", 15);
            Check("CompanyWords", 16);
            Check("Products", 21);
            Check("Jobs", 21);
            Check("Sentences", 15);
            var places = locale.GetProperty("Places").EnumerateArray().ToArray();
            Assert.True(places.Length >= (ukrainian ? 30 : 14), tag);
            Assert.Equal(places.Length, places.Select(x => (x.GetProperty("City").GetString(), x.GetProperty("Region").GetString())).Distinct().Count());
            Assert.All(places, place =>
            {
                Assert.False(string.IsNullOrWhiteSpace(place.GetProperty("City").GetString()));
                Assert.False(string.IsNullOrWhiteSpace(place.GetProperty("Region").GetString()));
                Assert.False(string.IsNullOrWhiteSpace(place.GetProperty("PostalCode").GetString()));
            });

            void Check(string field, int minimum)
            {
                var values = locale.GetProperty(field).EnumerateArray().Select(x => x.GetString()).ToArray();
                Assert.True(values.Length >= minimum, $"{tag}: {field}");
                Assert.All(values, value => Assert.False(string.IsNullOrWhiteSpace(value)));
                Assert.Equal(values.Length, values.Distinct(StringComparer.Ordinal).Count());
            }
        }
    }
}
