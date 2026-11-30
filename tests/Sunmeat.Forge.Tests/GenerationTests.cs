using System.Collections.Immutable;
using System.Globalization;
using System.Threading;

namespace Sunmeat.Forge.Tests;

public sealed class GenerationTests
{
    [Fact]
    public void SeededSnapshotIsStableAcrossSupportedRuntimes()
    {
        var forge = Forge.Create(42, "uk-UA");
        var first = forge.Generate<PersonRow>();
        var again = Forge.Create(42, "uk-UA").Generate<PersonRow>();
        Assert.Equal(first, again);
        Assert.Equal("Юрій Шиян", first.FullName);
        Assert.Equal("person-376563@example.test", first.ContactEmail);
        Assert.Equal(new DateOnly(1957, 12, 11), first.BirthDate);
        Assert.Equal("Сміла", first.City);
        Assert.Equal(first.ContactEmail, first.Username + "@example.test");
        Assert.Equal(first.FullName, first.FirstName + " " + first.LastName);
        Assert.Equal(first.City, first.Address.City);
        Assert.Equal(first.PostalCode, first.Address.PostalCode);
        var age = forge.Options.ReferenceDate.Year - first.BirthDate.Year;
        Assert.Equal(first.BirthDate.AddYears(age) > forge.Options.ReferenceDate ? age - 1 : age, first.Age);
        Assert.InRange(first.Age, 18, 75);
    }

    [Theory]
    [InlineData("en-US", "USD", "United States")]
    [InlineData("en-GB", "GBP", "United Kingdom")]
    [InlineData("uk-UA", "UAH", "Україна")]
    [InlineData("fr-FR", "EUR", "France")]
    [InlineData("de-DE", "EUR", "Deutschland")]
    [InlineData("es-ES", "EUR", "España")]
    [InlineData("it-IT", "EUR", "Italia")]
    [InlineData("pl-PL", "PLN", "Polska")]
    [InlineData("pt-BR", "BRL", "Brasil")]
    [InlineData("ja-JP", "JPY", "日本")]
    [InlineData("ar-SA", "SAR", "السعودية")]
    [InlineData("cs-CZ", "CZK", "Česko")]
    [InlineData("el-GR", "EUR", "Ελλάδα")]
    [InlineData("en-AU", "AUD", "Australia")]
    [InlineData("en-CA", "CAD", "Canada")]
    [InlineData("es-MX", "MXN", "México")]
    [InlineData("fi-FI", "EUR", "Suomi")]
    [InlineData("he-IL", "ILS", "ישראל")]
    [InlineData("hi-IN", "INR", "भारत")]
    [InlineData("ko-KR", "KRW", "대한민국")]
    [InlineData("nl-NL", "EUR", "Nederland")]
    [InlineData("pt-PT", "EUR", "Portugal")]
    [InlineData("ro-RO", "RON", "România")]
    [InlineData("sk-SK", "EUR", "Slovensko")]
    [InlineData("sv-SE", "SEK", "Sverige")]
    [InlineData("tr-TR", "TRY", "Türkiye")]
    [InlineData("zh-CN", "CNY", "中国")]
    [InlineData("zh-TW", "TWD", "臺灣")]
    public void LocalesHaveCoherentProfilesAndEntireGeneratorCatalog(string tag, string currency, string country)
    {
        var forge = Forge.Create(seed: 82, locale: tag);
        var person = forge.Person();
        Assert.Contains(tag, Forge.Locales);
        Assert.Equal(country, person.Address.Country);
        Assert.Equal(currency, forge.Sample(x => x.CurrencyCode()));
        Assert.NotEmpty(person.Address.City);
        Assert.NotEmpty(person.Address.Region);
        Assert.NotEmpty(person.Address.PostalCode);
        Assert.NotEmpty(person.Address.AddressLine);
        Assert.NotEmpty(forge.Sample(row => row.ProductName()));
        Assert.NotEmpty(forge.Sample(row => row.CompanyName()));
        Assert.NotEmpty(forge.Sample(row => row.JobTitle()));
        Assert.NotEmpty(forge.Sample(row => row.Sentence()));
        Assert.EndsWith("@example.test", person.Email, StringComparison.Ordinal);
        Assert.Equal("example.test", forge.Sample(row => row.Url().Host));
        Assert.Equal(tag switch
        {
            "ja-JP" => $"{person.LastName} {person.FirstName}",
            "ko-KR" or "zh-CN" or "zh-TW" => person.LastName + person.FirstName,
            _ => $"{person.FirstName} {person.LastName}"
        }, person.FullName);
        if (tag == "en-US") Assert.Matches(@"^\+1 202 555 01[0-9]{2}$", person.Phone);
        else if (tag == "en-GB") Assert.Matches(@"^\+44 7700 900[0-9]{3}$", person.Phone);
        else Assert.Contains('X', person.Phone);
    }

    [Fact]
    public void AddedLocalesUseRegionalAddressAndPhoneConventions()
    {
        var taiwan = Forge.Create(42, "zh-TW").Person();
        Assert.StartsWith(taiwan.Address.Region + taiwan.Address.City, taiwan.Address.AddressLine, StringComparison.Ordinal);
        Assert.EndsWith("號", taiwan.Address.AddressLine, StringComparison.Ordinal);
        Assert.Equal("+886 9XX XXX XXX", taiwan.Phone);
        var canada = Forge.Create(42, "en-CA").Person();
        Assert.Matches(@"^[0-9]+ ", canada.Address.AddressLine);
        Assert.Matches(@"^[A-Z][0-9][A-Z] [0-9][A-Z][0-9]$", canada.Address.PostalCode);
        Assert.Equal("+1 XXX XXX XXXX", canada.Phone);
        var turkey = Forge.Create(42, "tr-TR").Person();
        Assert.Matches(@" No: [0-9]+$", turkey.Address.AddressLine);
        Assert.Equal("+90 5XX XXX XX XX", turkey.Phone);
    }

    [Fact]
    public void UnsupportedLocaleAndInvalidOptionsFailExplicitly()
    {
        Assert.Throws<ArgumentException>(() => Forge.Create("xx-XX"));
        Assert.Throws<ArgumentOutOfRangeException>(() => Forge.Create(new ForgeOptions { MaxDepth = 0 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => Forge.Create(new ForgeOptions { ReferenceDate = DateOnly.MinValue }));
        Assert.Equal("uk-UA", Forge.Create("UK-ua").Options.Locale);
    }

    [Fact]
    public void BuiltInRecordsCanBeConfiguredAndScalarMembersCannotBeSilentlyIgnored()
    {
        var forge = Forge.Create(42);
        var profile = forge.For<ForgePerson>().Rule(x => x.Username).Value("fixture").Unique().Build().Generate();
        Assert.Equal("fixture@example.test", profile.Email);
        Assert.NotEmpty(profile.Address.City);
        Assert.Equal("FORGE_MEMBER", Assert.Throws<ForgeException>(() => forge.For<string>().Rule(x => x.Length).Value(4).Generate(1)).Code);
        Assert.Equal("FORGE_MEMBER", Assert.Throws<ForgeException>(() => forge.For<List<int>>().Rule(x => x.Count).Value(4).Generate(1)).Code);
    }

    [Fact]
    public void AliasesUseLocalizedValuesAndConvenienceMethodsRespectTheirContracts()
    {
        var profile = Forge.Create(18, "fr-FR").Generate<Aliases>();
        Assert.Equal("France", profile.Country);
        Assert.Equal("EUR", profile.CurrencyCode);
        Assert.Contains('X', profile.PhoneNumber);
        Assert.Contains("SARL", profile.CompanyName, StringComparison.Ordinal);
        Assert.StartsWith("SYN-", profile.Sku, StringComparison.Ordinal);
        Assert.StartsWith("https://example.test/", profile.Website, StringComparison.Ordinal);
        Assert.Equal("fixture-only", profile.Password);
        Assert.Equal("fixture-1", profile.Id);
        Assert.NotEmpty(profile.Description);
        Assert.NotEmpty(profile.ProductName);
        Assert.NotEmpty(profile.JobTitle);
        Assert.NotEmpty(profile.AddressLine1);
        Assert.NotEmpty(profile.Region);
        Assert.Contains(Forge.Generate<Status>(), Enum.GetValues<Status>());
        Assert.NotEmpty(Forge.FullName());
        Assert.EndsWith("@example.test", Forge.Email(), StringComparison.Ordinal);
        Assert.StartsWith("+1", Forge.Phone(), StringComparison.Ordinal);
        Assert.NotEmpty(Forge.City());
        Assert.NotEmpty(Forge.Address().AddressLine);
        Assert.NotEmpty(Forge.CompanyName());
        Assert.NotEmpty(Forge.ProductName());
        Assert.Equal(7, Forge.Int(7, 7));
        Assert.Equal(decimal.MaxValue, Forge.Decimal(decimal.MaxValue, decimal.MaxValue));
        Assert.False(Forge.Bool(0));
        Assert.Single(Forge.Stream<Guid>(1));
        Assert.Single(Forge.Dataset().Entity<Sale>(1).Build().Table<Sale>());
        Assert.Single(Forge.For<Sale>().Generate(1));
        var model = new Mutable { Name = "saved" };
        Forge.PopulateMissing(model);
        Assert.Equal("saved", model.Name);
        Forge.Populate(model);
        Assert.NotEqual("saved", model.Name);
    }

    [Fact]
    public void DirectGeneratorMethodsRespectLocaleAndSeed()
    {
        Assert.Equal("Україна", Forge.Country("uk-UA"));
        Assert.Equal("JPY", Forge.CurrencyCode("ja-JP"));
        Assert.Equal("France", Forge.Address("fr-FR").Country);
        Assert.StartsWith("+44", Forge.Phone("en-GB"), StringComparison.Ordinal);
        Assert.EndsWith("@example.test", Forge.Email("uk-UA"), StringComparison.Ordinal);
        Assert.NotEmpty(Forge.FirstName("uk-UA"));
        Assert.NotEmpty(Forge.LastName("fr-FR"));
        Assert.Throws<ArgumentException>(() => Forge.FirstName("xx-XX"));

        var first = Forge.Create(42, "uk-UA");
        var second = Forge.Create(42, "uk-UA");
        Assert.Equal(first.FirstName(), second.FirstName());
        Assert.Equal(first.LastName(), second.LastName());
        Assert.Equal(first.Username(), second.Username());
        Assert.Equal(first.Age(), second.Age());
        Assert.Equal(first.BirthDate(), second.BirthDate());
        Assert.Equal(first.City(), second.City());
        Assert.Equal(first.Region(), second.Region());
        Assert.Equal(first.PostalCode(), second.PostalCode());
        Assert.Equal(first.AddressLine(), second.AddressLine());
        Assert.Equal(first.CompanyName(), second.CompanyName());
        Assert.Equal(first.ProductName(), second.ProductName());
        Assert.Equal(first.JobTitle(), second.JobTitle());
        Assert.Equal(first.Sentence(), second.Sentence());
        Assert.Equal(first.Price(), second.Price());
        Assert.Equal(first.Sku(), second.Sku());
        Assert.Equal(first.Url(), second.Url());
        Assert.Equal(first.Guid(), second.Guid());
        Assert.Equal(first.Int(), second.Int());
        Assert.Equal(first.Long(), second.Long());
        Assert.Equal(first.Double(), second.Double());
        Assert.Equal(first.Decimal(), second.Decimal());
        Assert.Equal(first.Bool(), second.Bool());
        Assert.Equal(first.Enum<Status>(), second.Enum<Status>());
        Assert.Equal(42L, Forge.Long(42, 42));
        Assert.Equal(2.5, Forge.Double(2.5, 2.5));
        Assert.Equal("only", Forge.Pick(new[] { "only" }));
        var date = new DateOnly(2025, 1, 1);
        Assert.Equal(date, Forge.DateBetween(date, date));
        Assert.Contains(Forge.Enum<Status>(), System.Enum.GetValues<Status>());
    }

    [Fact]
    public void GenerationHandlesFieldsInitRequiredReadOnlyConstructorAndContainers()
    {
        var generated = Forge.Create(10).Generate<FixtureModel>();
        Assert.NotEmpty(generated.FirstName);
        Assert.NotEmpty(generated.LastName);
        Assert.NotEmpty(generated.Product.Name);
        Assert.Null(generated.Secret);
        Assert.NotEmpty(generated.Values);
        Assert.NotEmpty(generated.UniqueValues);
        Assert.NotEmpty(generated.Children);
        Assert.NotEmpty(generated.Tags);
        Assert.Equal(TimeSpan.Zero, generated.CreatedAt.Offset);
        Assert.True(generated.ValidFrom < generated.ExpiryDate);
        Assert.All(Forge.Generate<FixtureModel>(3), x => Assert.NotEmpty(x.Product.Name));
        Assert.Throws<ForgeException>(() => Forge.Generate<System.IO.Stream>());
    }

    [Fact]
    public void PopulatePreservesExistingValuesWhenAskedAndSkipsInitOnlyAndIgnoredMembers()
    {
        var row = new Mutable { Name = "Existing", Label = "Keep", Tag = "unchanged" };
        var forge = Forge.Create(14);
        forge.PopulateMissing(row);
        Assert.Equal("Existing", row.Name);
        Assert.EndsWith("@example.test", row.Email, StringComparison.Ordinal);
        forge.Populate(row);
        Assert.NotEqual("Existing", row.Name);
        Assert.Equal("Keep", row.Label);
        Assert.Equal("unchanged", row.Tag);
    }

    [Fact]
    public void PopulateMissingPreservesDefaultValuesAndFillsNullMembers()
    {
        var row = new PopulationDefaults();
        Forge.PopulateMissing(row);
        Assert.Equal(0, row.Id);
        Assert.Equal(0, row.Age);
        Assert.False(row.IsActive);
        Assert.Equal(0m, row.Price);
        Assert.Equal(Guid.Empty, row.Token);
        Assert.Equal(0, row.Quantity.GetValueOrDefault());
        Assert.True(row.Quantity.HasValue);
        Assert.True(row.Enabled.HasValue);
        Assert.False(row.Enabled.GetValueOrDefault());
        Assert.NotNull(row.Score);
        Assert.NotNull(row.Email);
    }

    [Fact]
    public void PopulateMissingCanExplicitlyReplaceNonNullableDefaultValues()
    {
        var row = new PopulationDefaults();
        var forge = Forge.Create(new ForgeOptions { Seed = 14, TreatDefaultValuesAsMissing = true });
        forge.PopulateMissing(row);
        Assert.Equal(1, row.Id);
        Assert.True(row.Age > 0);
        Assert.Equal(0, row.Quantity.GetValueOrDefault());
        Assert.True(row.Quantity.HasValue);
        Assert.True(row.Enabled.HasValue);
        Assert.False(row.Enabled.GetValueOrDefault());
    }

    [Fact]
    public void ObjectCyclesAndResourceLimitsAreBounded()
    {
        var forge = Forge.Create(22);
        Assert.Null(forge.Generate<Tree>().Parent);
        Assert.Empty(forge.Generate<Tree>().Children);
        var cyclic = Assert.Throws<ForgeException>(() => forge.Generate<RequiredCycle>());
        Assert.Equal("FORGE_CYCLE", cyclic.Code);
        Assert.Equal("$.Child", cyclic.Path);
        Assert.Equal("FORGE_LIMIT", Assert.Throws<ForgeException>(() => Forge.Create(new ForgeOptions { MaxNodes = 1 }).Generate<FixtureModel>()).Code);
        Assert.Throws<ArgumentOutOfRangeException>(() => Forge.Create(new ForgeOptions { MaxRows = 1 }).Generate<int>(2));
        Assert.Empty(Forge.Create(new ForgeOptions { MaxCollectionSize = 0 }).Generate<List<int>>());
        Assert.Equal("FORGE_REQUIRED", Assert.Throws<ForgeException>(() => forge.Generate<IgnoredRequired>()).Code);
    }

    [Fact]
    public void RulesSupportDependenciesRangesConditionsAndUniqueness()
    {
        var generation = Forge.Create(9).For<Sale>()
            .Rule(x => x.Total).Use(row => row.Get<int>(nameof(Sale.Units)) * row.Get<decimal>(nameof(Sale.Price)), x => x.Units, x => x.Price)
            .Rule(x => x.Price).Between(10m, 15m)
            .Rule(x => x.Units).Between(2, 6)
            .Rule(x => x.Id).Sequential().Unique()
            .Rule(x => x.Paid).Value(true).When(row => row.Index % 2 == 0)
            .Require(x => x.Price > 11)
            .Build();
        var first = generation.Stream(100);
        var rows = first.ToArray();
        Assert.Equal(rows, first.ToArray());
        Assert.Equal(Enumerable.Range(1, rows.Length), rows.Select(x => x.Id));
        Assert.All(rows, x => Assert.Equal(x.Units * x.Price, x.Total));
        Assert.All(rows, x => Assert.InRange(x.Price, 11m, 15m));
        Assert.All(rows.Where(x => x.Id % 2 == 1), x => Assert.True(x.Paid));
        Assert.NotEqual(rows[0], generation.Generate());
    }

    [Fact]
    public void ImpossibleRulesFailWithStableErrors()
    {
        var forge = Forge.Create(new ForgeOptions { Seed = 1, MaxAttempts = 3 });
        var unique = forge.For<Sale>().Rule(x => x.Id).Value(1).Unique();
        Assert.Equal("FORGE_ATTEMPTS", Assert.Throws<ForgeException>(() => unique.Generate(2)).Code);
        var required = forge.For<Sale>().Require(_ => false);
        Assert.Equal("FORGE_ATTEMPTS", Assert.Throws<ForgeException>(() => required.Generate(1)).Code);
        var cycle = forge.For<Sale>().Rule(x => x.Id).Use(_ => 1, x => x.Units).Rule(x => x.Units).Use(_ => 2, x => x.Id);
        Assert.Equal("FORGE_DEPENDENCY", Assert.Throws<ForgeException>(() => cycle.Generate(1)).Code);
    }

    [Fact]
    public void StreamsAreLazyRepeatableCancelableAndAllowConcurrentOperations()
    {
        var forge = Forge.Create(44);
        using var token = new CancellationTokenSource();
        using var enumerator = forge.Stream<PersonRow>(1_000_000, token.Token).GetEnumerator();
        Assert.True(enumerator.MoveNext());
        token.Cancel();
        Assert.Throws<OperationCanceledException>(() => enumerator.MoveNext());
        var expected = Forge.Create(44).Stream<Guid>(1000).ToArray();
        var stream = Forge.Create(44).Stream<Guid>(1000);
        Parallel.For(0, 4, _ => Assert.Equal(expected, stream.ToArray()));
        var concurrent = new Guid[500];
        Parallel.For(0, concurrent.Length, index => concurrent[index] = forge.Generate<Guid>());
        Assert.Equal(concurrent.Length, concurrent.Distinct().Count());
    }

    [Fact]
    public void SeededOutputIsIndependentOfAmbientCulture()
    {
        var before = CultureInfo.CurrentCulture;
        var expected = Forge.Create(4).Generate<PersonRow>();
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
            Assert.Equal(expected, Forge.Create(4).Generate<PersonRow>());
        }
        finally { CultureInfo.CurrentCulture = before; }
    }

    public sealed record PersonRow(string FirstName, string LastName, string FullName, string Username, string ContactEmail, int Age,
        DateOnly BirthDate, ForgeAddress Address, string City, string PostalCode);
    public sealed record Product(string Name, decimal Price);
    public sealed record Sale(int Id, int Units, decimal Price, decimal Total, bool Paid);
    public enum Status { Available, Pending }
    public sealed record Aliases(string Id, string AddressLine1, string Region, string Country, string CurrencyCode,
        string PhoneNumber, string CompanyName, string Sku, string JobTitle, string Website, string Description, string ProductName, string Password);
    public sealed class FixtureModel
    {
        public string FirstName = "";
        public required string LastName { get; init; }
        public Product Product { get; set; } = null!;
        [ForgeIgnore] public string? Secret { get; set; }
        public int[] Values { get; set; } = [];
        public HashSet<Guid> UniqueValues { get; set; } = [];
        public ImmutableArray<Product> Children { get; set; }
        public IReadOnlyDictionary<int, string> Tags { get; set; } = null!;
        public DateTimeOffset CreatedAt { get; set; }
        public DateOnly ValidFrom { get; set; }
        public DateOnly ExpiryDate { get; set; }
    }
    public sealed class Mutable
    {
        public string Name { get; set; } = "";
        public string Email { get; set; } = "";
        public string Label { get; init; } = "";
        [ForgeIgnore] public string Tag { get; set; } = "";
    }
    public sealed class PopulationDefaults
    {
        public int Id { get; set; }
        public int Age;
        public bool IsActive { get; set; }
        public decimal Price { get; set; }
        public Guid Token { get; set; }
        public int? Quantity { get; set; } = 0;
        public bool? Enabled { get; set; } = false;
        public int? Score { get; set; }
        public string? Email { get; set; }
    }
    public sealed class Tree
    {
        public Tree? Parent { get; set; }
        public List<Tree> Children { get; set; } = [];
    }
    public sealed class RequiredCycle { public required RequiredCycle Child { get; set; } }
    public sealed class IgnoredRequired { [ForgeIgnore] public required string Name { get; set; } }
}
