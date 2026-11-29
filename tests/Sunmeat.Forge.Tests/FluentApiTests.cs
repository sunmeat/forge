namespace Sunmeat.Forge.Tests;

public sealed class FluentApiTests
{
    [Fact]
    public void ChoiceRulesFreezeInputsAndSupportSeededStreams()
    {
        string[] choices = ["reader", "editor"];
        (string Value, double Weight)[] weighted = [("active", 1), ("disabled", 0)];
        var rules = Forge.Create(42).For<Account>()
            .Rule(x => x.Role).OneOf(choices)
            .Rule(x => x.Status).Weighted(weighted)
            .Rule(x => x.Id).Sequential(10L).Unique()
            .Rule(x => x.Score).Between(1d, 2d)
            .Build();
        choices[0] = "changed";
        weighted[0] = ("changed", 1);
        var stream = rules.Stream(20);
        var rows = stream.ToArray();
        Assert.Equal(rows, stream.ToArray());
        Assert.All(rows, row =>
        {
            Assert.Contains(row.Role, new[] { "reader", "editor" });
            Assert.Equal("active", row.Status);
            Assert.InRange(row.Score, 1d, 2d);
        });
        Assert.Equal(Enumerable.Range(10, 20).Select(x => (long)x), rows.Select(x => x.Id));
    }

    [Fact]
    public void ConditionalFallbackAndComputedDependenciesWorkForRecords()
    {
        var rows = Forge.Create(42).For<Sale>()
            .Rule(x => x.Quantity).Value(3)
            .Rule(x => x.Price).Value(4m)
            .Rule(x => x.Total).Compute(row => row.Get<int>(nameof(Sale.Quantity)) * row.Get<decimal>(nameof(Sale.Price)), x => x.Quantity, x => x.Price)
            .Rule(x => x.Label).Value("large").When(row => row.Get<decimal>(nameof(Sale.Total)) > 10, x => x.Total).Otherwise("small")
            .Generate(3);
        Assert.All(rows, row => { Assert.Equal(12m, row.Total); Assert.Equal("large", row.Label); });
        var other = Forge.Create(42).For<Sale>()
            .Rule(x => x.Label).Value("yes").When(_ => false).Otherwise("no").Generate();
        Assert.Equal("no", other.Label);
    }

    [Fact]
    public void NullProbabilityComposesWithRulesAndAutomaticGeneration()
    {
        var forge = Forge.Create(42);
        var row = forge.For<OptionalRow>()
            .Rule(x => x.Note).Value("kept").NullProbability(0)
            .Rule(x => x.Quantity).NullProbability(1)
            .Generate();
        Assert.Equal("kept", row.Note);
        Assert.Null(row.Quantity);
        var automatic = forge.For<OptionalRow>().Rule(x => x.Note).NullProbability(0).Generate();
        Assert.NotNull(automatic.Note);
        Assert.Throws<ArgumentOutOfRangeException>(() => forge.For<OptionalRow>().Rule(x => x.Note).NullProbability(double.NaN));
        Assert.Equal("FORGE_MEMBER_VALUE", Assert.Throws<ForgeException>(() =>
            forge.For<Account>().Rule(x => x.Role).NullProbability(1).Generate()).Code);
    }

    [Fact]
    public void IgnorePreservesInitializerAndRejectsUnsafeContracts()
    {
        var forge = Forge.Create(42);
        var row = forge.For<MutableRow>().Ignore(x => x.Label).Rule(x => x.Count).Value(8).Generate();
        Assert.Equal("initial", row.Label);
        Assert.Equal(8, row.Count);
        Assert.Equal("FORGE_MEMBER", Assert.Throws<ForgeException>(() => forge.For<Sale>().Ignore(x => x.Label).Generate()).Code);
        Assert.Equal("FORGE_MEMBER", Assert.Throws<ForgeException>(() => forge.For<RequiredRow>().Ignore(x => x.Label).Generate()).Code);
        Assert.Equal("FORGE_MEMBER", Assert.Throws<ForgeException>(() => forge.For<MutableRow>().Rule(x => x.Label).Ignore().Unique().Generate()).Code);
        Assert.Equal("FORGE_DEPENDENCY", Assert.Throws<ForgeException>(() => forge.For<MutableRow>()
            .Ignore(x => x.Label).Rule(x => x.Count).Compute(row => row.Get<string>(nameof(MutableRow.Label)).Length, x => x.Label).Generate()).Code);
    }

    [Fact]
    public void DistributionRulesAndValidationAreAvailableWithoutCallbacks()
    {
        var row = Forge.Create(42).For<Statistics>()
            .Rule(x => x.NormalValue).Normal(5, 1)
            .Rule(x => x.Count).Poisson(0)
            .Rule(x => x.Trials).Binomial(4, 1)
            .Rule(x => x.Ratio).Between(0.25f, 0.25f)
            .Generate();
        Assert.True(double.IsFinite(row.NormalValue));
        Assert.Equal(0, row.Count);
        Assert.Equal(4, row.Trials);
        Assert.Equal(0.25f, row.Ratio);
        Assert.Throws<ArgumentException>(() => Forge.For<Account>().Rule(x => x.Role).OneOf());
        Assert.Throws<ArgumentOutOfRangeException>(() => Forge.For<Account>().Rule(x => x.Status).Weighted(("none", 0)));
    }

    public sealed record Account(long Id, string Role, string Status, double Score);
    public sealed record Sale(int Quantity, decimal Price, decimal Total, string Label);
    public sealed record OptionalRow(string? Note, int? Quantity);
    public sealed record Statistics(double NormalValue, int Count, int Trials, float Ratio);
    public sealed class MutableRow
    {
        public string Label { get; set; } = "initial";
        public int Count { get; set; }
    }
    public sealed class RequiredRow
    {
        public required string Label { get; set; }
    }
}
