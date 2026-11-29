using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using Sunmeat.Forge;

Console.OutputEncoding = new System.Text.UTF8Encoding(false);
var json = new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.Create(UnicodeRanges.All) };
if (args is ["--examples", var folder])
{
    Directory.CreateDirectory(folder);
    var forge = Forge.Create(42, "uk-UA");
    await File.WriteAllTextAsync(Path.Combine(folder, "locales.txt"), Locales(42));
    await File.WriteAllTextAsync(Path.Combine(folder, "object.json"), JsonSerializer.Serialize(forge.Generate<PersonRow>(), json));
    var related = Related(forge, 4);
    await File.WriteAllTextAsync(Path.Combine(folder, "dataset.json"), JsonSerializer.Serialize(new { Customers = related.Table<Customer>(), Orders = related.Table<Order>() }, json));
    await File.WriteAllTextAsync(Path.Combine(folder, "report.html"), ForgeExport.HtmlPreview(related.Table<Order>(), "Forge · Order preview", 3));
    await File.WriteAllTextAsync(Path.Combine(folder, "distributions.txt"), Stats(forge));
    ForgeExport.Save(related.Table<Order>(), Path.Combine(folder, "orders.sql"), options: new ForgeExportOptions { TableName = "Orders" });
    return;
}

const string menu = """
    Sunmeat.Forge Playground
    Forge your data. Fuel your ideas.

    1. Generate a correlated profile
    2. Compare bundled locales
    3. Generate objects
    4. Generate a related dataset
    5. Sample distributions
    6. Export fixtures
    7. Save an offline HTML preview
    8. Show edge and invalid fixtures
    0. Exit
    """;
Console.WriteLine(menu);
var tag = Read("Locale [en-US]");
var seed = Number(Read("Seed [42]"), 42, long.MinValue, long.MaxValue);
var count = (int)Number(Read("Rows [3]"), 3, 1, 1000);
ForgeGenerator active;
try { active = Forge.Create(seed, string.IsNullOrWhiteSpace(tag) ? "en-US" : tag); }
catch (ArgumentException error) { Console.WriteLine(error.Message); return; }
while (true)
{
    try
    {
        var choice = Read("Select");
        switch (choice)
        {
            case "1": Print(active.Person()); break;
            case "2": Console.WriteLine(Locales(seed)); break;
            case "3": Print(active.Generate<PersonRow>(count)); break;
            case "4":
                var set = Related(active, count);
                Print(new { Customers = set.Table<Customer>(), Orders = set.Table<Order>() });
                break;
            case "5": Console.WriteLine(Stats(active)); break;
            case "6":
                var path = Read("File path (.json, .jsonl, .csv, .xml or .sql)");
                if (!string.IsNullOrWhiteSpace(path)) ForgeExport.Save(active.Stream<PersonRow>(count), path);
                break;
            case "7":
                var report = Read("Report path");
                if (!string.IsNullOrWhiteSpace(report)) await File.WriteAllTextAsync(report, ForgeExport.HtmlPreview(active.Stream<PersonRow>(count), "Forge · Fixture preview", Math.Min(count, 20)));
                break;
            case "8": Print(new { Edges = ForgeFixtures.Text(), InvalidEmails = ForgeFixtures.InvalidEmails() }); break;
            case "0" or null: return;
            default: Console.WriteLine(menu); break;
        }
    }
    catch (Exception error) when (error is ForgeException or ArgumentException or IOException or UnauthorizedAccessException)
    { Console.WriteLine(error.Message); }
}

void Print<T>(T item) => Console.WriteLine(JsonSerializer.Serialize(item, json));
static string? Read(string label) { Console.Write(label + ": "); return Console.ReadLine(); }
static long Number(string? value, long fallback, long minimum, long maximum) =>
    long.TryParse(value, CultureInfo.InvariantCulture, out var result) && result >= minimum && result <= maximum ? result : fallback;
static string Locales(long seed) => string.Join('\n', Forge.Locales.Select(tag =>
{
    var profile = Forge.Create(seed, tag).Person();
    return $"{tag}    {profile.FullName}    {profile.Address.City}";
}));
static ForgeDataset Related(ForgeGenerator forge, int count) => forge.Dataset().Entity<Customer>(count).Entity<Order>(count * 2)
    .OneToMany((Customer row) => row.Id, (Order row) => row.CustomerId).Build();
static string Stats(ForgeGenerator forge) => forge.Sample(row =>
{
    const int count = 1000;
    var data = Enumerable.Range(0, count).Select(_ => row.Normal(100, 15)).ToArray();
    var edges = new[] { 70d, 80, 90, 100, 110, 120, 130 };
    var labels = new[] { " <70", "70–80", "80–90", "90–100", "100–110", "110–120", "120–130", " ≥130" };
    var bins = new int[edges.Length + 1];
    foreach (var value in data) bins[edges.Count(edge => value >= edge)]++;
    return FormattableString.Invariant($"Normal(100, 15)  ·  {count} samples  ·  mean {data.Average():0.00}\n\n") +
        string.Join('\n', labels.Select((label, index) => FormattableString.Invariant($"{label,7}  {bins[index],4}  {new string('█', bins[index] / 8)}")));
});

internal sealed record PersonRow(int Id, string FullName, string Email, DateOnly BirthDate, int Age, ForgeAddress Address);
internal sealed record Customer(int Id, string Name);
internal sealed record Order(int Id, int CustomerId, decimal Price, DateOnly CreatedAt);
