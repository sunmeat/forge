using System.Text;
using System.Text.Json;
using System.Xml.Linq;

namespace Sunmeat.Forge.Tests;

public sealed class DatasetAndExportTests
{
    [Fact]
    public void RelatedTablesAreReproducibleAndKeepAllForeignKeysValid()
    {
        var dataset = Generate(7);
        var repeat = Generate(7);
        Assert.Equal(dataset.Table<Order>(), repeat.Table<Order>());
        Assert.Equal(dataset.Table<Link>(), repeat.Table<Link>());
        var parents = dataset.Table<Customer>().Select(x => x.Id).ToHashSet();
        var products = dataset.Table<Product>().Select(x => x.Id).ToHashSet();
        Assert.All(dataset.Table<Order>(), order => Assert.Contains(order.CustomerId, parents));
        Assert.All(dataset.Table<Profile>(), profile => Assert.Contains(profile.CustomerId, parents));
        Assert.Equal(3, dataset.Table<Profile>().Select(x => x.CustomerId).Distinct().Count());
        Assert.All(dataset.Table<Link>(), link =>
        {
            Assert.Contains(link.CustomerId, parents);
            Assert.Contains(link.ProductId, products);
        });
        Assert.Equal(12, dataset.Table<Link>().Select(x => (x.CustomerId, x.ProductId)).Distinct().Count());
        Assert.All(dataset.Table<Ticket>(), ticket => Assert.Null(ticket.CustomerId));
        Assert.Throws<KeyNotFoundException>(() => dataset.Table<Guid>());
    }

    [Fact]
    public void InvalidRelationshipsFailBeforeReturningPartialDatasets()
    {
        var forge = Forge.Create(1);
        var noParents = forge.Dataset().Entity<Customer>(0).Entity<Order>(1).OneToMany((Customer x) => x.Id, (Order x) => x.CustomerId);
        Assert.Equal("FORGE_RELATIONSHIP", Assert.Throws<ForgeException>(() => noParents.Build()).Code);
        var duplicate = forge.Dataset().Entity<Customer>(2).Entity<Order>(1).OneToMany((Customer _) => 1, (Order x) => x.CustomerId);
        Assert.Equal("FORGE_RELATIONSHIP", Assert.Throws<ForgeException>(() => duplicate.Build()).Code);
        var tooMany = forge.Dataset().Entity<Customer>(1).Entity<Order>(2).OneToOne((Customer x) => x.Id, (Order x) => x.CustomerId);
        Assert.Equal("FORGE_RELATIONSHIP", Assert.Throws<ForgeException>(() => tooMany.Build()).Code);
        var cyclic = forge.Dataset().Entity<Customer>(1).OneToMany((Customer x) => x.Id, (Customer x) => x.Id);
        Assert.Equal("FORGE_RELATIONSHIP", Assert.Throws<ForgeException>(() => cyclic.Build()).Code);
        var unknown = forge.Dataset().Entity<Order>(1).OneToMany((Customer x) => x.Id, (Order x) => x.CustomerId);
        Assert.Equal("FORGE_RELATIONSHIP", Assert.Throws<ForgeException>(() => unknown.Build()).Code);
        var optional = forge.Dataset().Entity<Customer>(0).Entity<Ticket>(1).Optional((Customer x) => x.Id, (Ticket x) => x.CustomerId);
        Assert.Null(Assert.Single(optional.Build().Table<Ticket>()).CustomerId);
        var invalidStoredKey = forge.Dataset().Entity<Customer>(1).Entity<BrokenLink>(1)
            .OneToMany((Customer x) => x.Id, (BrokenLink x) => x.CustomerId);
        Assert.Equal("FORGE_RELATIONSHIP", Assert.Throws<ForgeException>(() => invalidStoredKey.Build()).Code);
        var exhaustedPairs = forge.Dataset().Entity<Customer>(1).Entity<Product>(1).Entity<Link>(2)
            .ManyToMany((Customer x) => x.Id, (Product x) => x.Id, (Link x) => x.CustomerId, (Link x) => x.ProductId);
        Assert.Equal("FORGE_RELATIONSHIP", Assert.Throws<ForgeException>(() => exhaustedPairs.Build()).Code);
    }

    [Fact]
    public void StreamingJsonAndXmlRepresentUnicodeNestedAndNullValuesWithoutRevealingIgnoredMembers()
    {
        var rows = new[] { new ExportRow("Київ & 東京", -12.60m, new Customer(1, "A"), null, "private-fixture") };
        using var json = JsonDocument.Parse(Render(rows, ForgeFormat.Json));
        var row = Assert.Single(json.RootElement.EnumerateArray());
        Assert.Equal("Київ & 東京", row.GetProperty(nameof(ExportRow.Text)).GetString());
        Assert.Equal(-12.60m, row.GetProperty(nameof(ExportRow.Price)).GetDecimal());
        Assert.False(row.TryGetProperty(nameof(ExportRow.Ignored), out _));
        var jsonl = Render(rows.Concat(rows), ForgeFormat.JsonLines);
        Assert.Equal(2, jsonl.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length);
        var xml = XDocument.Parse(Render(rows, ForgeFormat.Xml));
        var fields = xml.Root!.Element("row")!.Elements("field").ToDictionary(x => x.Attribute("name")!.Value);
        Assert.Equal("Київ & 東京", fields[nameof(ExportRow.Text)].Value);
        Assert.Equal("true", fields[nameof(ExportRow.Note)].Attribute("null")!.Value);
        Assert.Equal(2, fields[nameof(ExportRow.Item)].Elements("field").Count());
        Assert.DoesNotContain(nameof(ExportRow.Ignored), fields.Keys);
    }

    [Fact]
    public void CsvProtectsFormulasAndRetainsSignedNumbersAndExactEscaping()
    {
        var rows = new[] { new ExportRow(" =1+2, \"label\"\ncontinued", -12.60m, null, null, "private-fixture") };
        var csv = Render(rows, ForgeFormat.Csv);
        Assert.StartsWith("Item,Note,Price,Text\n", csv, StringComparison.Ordinal);
        Assert.Contains("-12.60,\"' =1+2, \"\"label\"\"\ncontinued\"", csv, StringComparison.Ordinal);
        Assert.DoesNotContain("private-fixture", csv, StringComparison.Ordinal);
        var roundTrip = Render(rows, ForgeFormat.Csv, new ForgeExportOptions { Delimiter = ';', ProtectCsvFormulas = false });
        Assert.Contains("Item;Note;Price;Text", roundTrip, StringComparison.Ordinal);
        Assert.DoesNotContain("' =1+2", roundTrip, StringComparison.Ordinal);
    }

    [Fact]
    public void WideIntegersNativeIntegersAndUnicodeScalarsRemainLosslessInExports()
    {
        var number = System.Numerics.BigInteger.One << 200;
        var rows = new[] { new { Wide = number, Native = (nint)(-23), Unsigned = (nuint)53, Text = new Rune(0x1f9ea), Values = new[] { 1, 2 } } };
        using var json = JsonDocument.Parse(Render(rows, ForgeFormat.Json));
        var row = Assert.Single(json.RootElement.EnumerateArray());
        Assert.Equal(number.ToString(System.Globalization.CultureInfo.InvariantCulture), row.GetProperty("Wide").GetRawText());
        Assert.Equal("🧪", row.GetProperty("Text").GetString());
        Assert.Equal(-23, row.GetProperty("Native").GetInt32());
        Assert.Equal(53u, row.GetProperty("Unsigned").GetUInt32());
        var xml = XDocument.Parse(Render(rows, ForgeFormat.Xml));
        Assert.Equal(["1", "2"], xml.Descendants("item").Select(value => value.Value));
        Assert.Contains("CAST(X'" + Convert.ToHexString(Encoding.UTF8.GetBytes("🧪")) + "' AS TEXT)", Render(rows, ForgeFormat.Sql), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(".json", "[")]
    [InlineData(".csv", "Id,Name")]
    [InlineData(".xml", "<?xml")]
    [InlineData(".sql", "INSERT INTO")]
    public void SaveAutomaticallyChoosesEachExportFormat(string extension, string prefix)
    {
        var directory = Directory.CreateTempSubdirectory("forge-inferred-");
        try
        {
            var path = Path.Combine(directory.FullName, "example" + extension);
            Forge.Save<Customer>(1, path);
            Assert.StartsWith(prefix, File.ReadAllText(path), StringComparison.Ordinal);
        }
        finally { directory.Delete(recursive: true); }
    }

    [Theory]
    [InlineData(ForgeSqlDialect.SQLite, "CAST(X'", "\"Names\"\"Localized\"")]
    [InlineData(ForgeSqlDialect.SqlServer, "CONVERT(nvarchar(max),0x", "[Names]]Localized]")]
    [InlineData(ForgeSqlDialect.PostgreSql, "convert_from(decode('", "\"Names\"\"Localized\"")]
    [InlineData(ForgeSqlDialect.MySql, "CONVERT(X'", "`Names``Localized`")]
    public void SqlUsesQuotedIdentifiersAndByteLiterals(ForgeSqlDialect dialect, string literal, string identifier)
    {
        var name = dialect == ForgeSqlDialect.SqlServer ? "Names]Localized" : dialect == ForgeSqlDialect.MySql ? "Names`Localized" : "Names\"Localized";
        var sql = Render(new[] { new Customer(1, "O'Brien \\ Київ") }, ForgeFormat.Sql, new ForgeExportOptions { TableName = name, SqlDialect = dialect });
        Assert.StartsWith("INSERT INTO " + identifier, sql, StringComparison.Ordinal);
        Assert.Contains(literal, sql, StringComparison.Ordinal);
        Assert.DoesNotContain("O'Brien", sql, StringComparison.Ordinal);
        var bytes = dialect == ForgeSqlDialect.SqlServer ? Encoding.Unicode.GetBytes("O'Brien \\ Київ") : Encoding.UTF8.GetBytes("O'Brien \\ Київ");
        Assert.Contains(Convert.ToHexString(bytes), sql, StringComparison.Ordinal);
        Assert.EndsWith(");\n", sql, StringComparison.Ordinal);
    }

    [Fact]
    public void HtmlReportEncodesUntrustedContentAndLimitsThePreview()
    {
        var report = ForgeExport.HtmlPreview(new[] { new Customer(1, "<fixture>"), new Customer(2, "ignored-by-limit") }, "<Report>", 1);
        Assert.Contains("&lt;Report&gt;", report, StringComparison.Ordinal);
        Assert.DoesNotContain("<fixture>", report, StringComparison.Ordinal);
        Assert.DoesNotContain("ignored-by-limit", report, StringComparison.Ordinal);
        Assert.Contains("fixture", report, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FileExportIsAtomicAndHonorsCancellationAndByteEncoding()
    {
        var directory = Directory.CreateTempSubdirectory("forge-export-");
        try
        {
            var path = Path.Combine(directory.FullName, "people.jsonl");
            var forge = Forge.Create(32, "uk-UA");
            ForgeExport.Save(forge.Stream<Customer>(5), path);
            var previous = await File.ReadAllBytesAsync(path);
            Assert.False(previous.AsSpan().StartsWith(Encoding.UTF8.Preamble));
            Assert.Equal(5, (await File.ReadAllLinesAsync(path)).Length);
            var error = Assert.Throws<ForgeException>(() => ForgeExport.Save(forge.Stream<Customer>(6), path, options: new ForgeExportOptions { MaxRows = 5 }));
            Assert.Equal("FORGE_EXPORT_LIMIT", error.Code);
            Assert.Equal(previous, await File.ReadAllBytesAsync(path));
            using var token = new CancellationTokenSource();
            token.Cancel();
            Assert.Throws<OperationCanceledException>(() => ForgeExport.Save(forge.Stream<Customer>(5), path, cancellationToken: token.Token));
            Assert.Single(directory.GetFiles());
            Assert.Throws<ArgumentException>(() => ForgeExport.Save(Array.Empty<Customer>(), Path.Combine(directory.FullName, "file.xlsx")));
        }
        finally { directory.Delete(recursive: true); }
    }

    public sealed record Customer(int Id, string Name);
    public sealed record Order(int Id, int CustomerId, decimal Price);
    public sealed record Product(int Id, string Name);
    public sealed record Profile(int Id, int CustomerId);
    public sealed record Link(int CustomerId, int ProductId);
    public sealed record Ticket(int Id, int? CustomerId);
    public sealed class BrokenLink
    {
        public BrokenLink(int customerId) => CustomerId = customerId + 1;
        public int CustomerId { get; }
    }
    public sealed record ExportRow(string Text, decimal Price, Customer? Item, string? Note, [property: ForgeIgnore] string Ignored);

    private static ForgeDataset Generate(long seed) => Forge.Create(seed).Dataset().Entity<Order>(100).Entity<Customer>(3)
        .Entity<Product>(4).Entity<Link>(12).Entity<Ticket>(3).Entity<Profile>(3)
        .OneToMany((Customer x) => x.Id, (Order x) => x.CustomerId)
        .OneToOne((Customer x) => x.Id, (Profile x) => x.CustomerId)
        .Optional((Customer x) => x.Id, (Ticket x) => x.CustomerId, 1)
        .ManyToMany((Customer x) => x.Id, (Product x) => x.Id, (Link x) => x.CustomerId, (Link x) => x.ProductId)
        .Build();

    private static string Render<T>(IEnumerable<T> rows, ForgeFormat format, ForgeExportOptions? options = null)
    {
        using var output = new MemoryStream();
        ForgeExport.Write(rows, output, format, options);
        Assert.True(output.CanWrite);
        return Encoding.UTF8.GetString(output.ToArray());
    }
}
