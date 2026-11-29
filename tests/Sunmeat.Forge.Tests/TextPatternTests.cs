using System.Text.RegularExpressions;

namespace Sunmeat.Forge.Tests;

public sealed class TextPatternTests
{
    [Fact]
    public void MasksHavePredictableCharacterClassesAndEscapes()
    {
        var forge = Forge.Create(42);
        Assert.Matches(@"^ORD-[0-9]{4}-[A-Z]{2}$", forge.Pattern("ORD-####-??"));
        Assert.Matches(@"^[a-z]{3}-[A-Z0-9]{4}$", forge.Pattern("@@@-****"));
        Assert.Equal("#?@*\\", Forge.Pattern(@"\#\?\@\*\\"));
        Assert.Equal("Київ", Forge.Pattern("Київ"));
        Assert.Equal("", Forge.Pattern(""));
        Assert.Throws<ArgumentException>(() => Forge.Pattern("\\"));
        Assert.Throws<ArgumentOutOfRangeException>(() => Forge.Pattern(new string('#', 2049)));
    }

    [Theory]
    [InlineData("[A-Z]{3}[0-9]{5}")]
    [InlineData(@"^(?:AB|CD)-\d{2,5}$")]
    [InlineData(@"(x|yz)+[a-z]?")]
    [InlineData(@"[^a-z0-9]{2}\w\s")]
    [InlineData(@"[А-Я]{2}[0-9]+")]
    [InlineData(@"a{0,}b*?c?")]
    [InlineData(@"\[\]\(\)\.\$\^")]
    [InlineData(@"a|")]
    [InlineData("")]
    public void SupportedExpressionsProduceFullMatches(string expression)
    {
        var forge = Forge.Create(42);
        var validator = new Regex(@"\A(?:" + expression + @")\z", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
        for (var i = 0; i < 50; i++) Assert.Matches(validator, forge.Regex(expression));
    }

    [Theory]
    [InlineData(@"(?=abc)abc")]
    [InlineData(@"(a)\1")]
    [InlineData(@"\p{L}+")]
    [InlineData("a{257}")]
    [InlineData("(a{256}){256}")]
    [InlineData("a{5,2}")]
    [InlineData("[z-a]")]
    [InlineData("[a-z-[b]]")]
    [InlineData("(?i)abc")]
    [InlineData("(abc")]
    public void UnsupportedOrOversizedExpressionsFailExplicitly(string expression) =>
        Assert.ThrowsAny<ArgumentException>(() => Forge.Regex(expression));

    [Fact]
    public void FluentRulesReusePatternsAndPreserveSeedsAndUniqueness()
    {
        var forge = Forge.Create(42);
        var stream = forge.For<Order>()
            .Rule(x => x.Code).Pattern("ORD-########").Unique()
            .Rule(x => x.Sku).Regex("[A-Z]{3}-[0-9]{5}")
            .Stream(100);
        var first = stream.ToArray();
        Assert.Equal(first, stream.ToArray());
        Assert.Equal(first.Length, first.Select(x => x.Code).Distinct().Count());
        Assert.All(first, row =>
        {
            Assert.Matches(@"^ORD-\d{8}$", row.Code);
            Assert.Matches(@"^[A-Z]{3}-\d{5}$", row.Sku);
        });
        Assert.Equal(Forge.Create(42).Regex("[A-Z]{8}"), Forge.Create(42).Regex("[A-Z]{8}"));
        Assert.Matches(@"^[0-9]{4}$", forge.Sample(row => row.Pattern("####")));
    }

    public sealed record Order(string Code, string Sku);
}
