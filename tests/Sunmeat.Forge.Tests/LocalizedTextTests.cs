using System.Globalization;

namespace Sunmeat.Forge.Tests;

public sealed class LocalizedTextTests
{
    [Fact]
    public void TextGeneratorsUseLocaleSpacingAndAreReproducible()
    {
        var first = Forge.Create(42, "uk-UA");
        var second = Forge.Create(42, "uk-UA");
        Assert.Equal(first.Word(), second.Word());
        var words = first.Words(8);
        Assert.Equal(words, second.Words(8));
        Assert.Equal(8, words.Split(' ').Length);
        Assert.Equal(first.Sentences(3), second.Sentences(3));
        Assert.Equal(first.Paragraph(), second.Paragraph());
        Assert.Equal(3, first.Paragraphs(3).Split("\n\n", StringSplitOptions.None).Length);
        Assert.DoesNotContain(' ', Forge.Words(8, "zh-TW"));
        Assert.DoesNotContain(' ', Forge.Sentences(3, "zh-TW"));
        Assert.StartsWith("Lorem ipsum", Forge.LoremIpsum(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("uk-UA")]
    [InlineData("hi-IN")]
    [InlineData("zh-CN")]
    [InlineData("he-IL")]
    public void TextLengthCountsCompleteUnicodeTextElements(string tag)
    {
        var forge = Forge.Create(42, tag);
        var longText = forge.Text(321);
        Assert.Equal(321, new StringInfo(longText).LengthInTextElements);
        Assert.InRange(new StringInfo(forge.Text(5, 19)).LengthInTextElements, 5, 19);
        Assert.Equal(1, new StringInfo(Forge.Text(1, tag)).LengthInTextElements);
        Assert.Equal(0, Forge.Text(0, 0, tag).Length);

        var full = Forge.Create(42, tag).Sentence();
        var elements = StringInfo.ParseCombiningCharacters(full);
        for (var length = 1; length < elements.Length; length++)
            Assert.Equal(full[..elements[length]], Forge.Create(42, tag).Text(length));
    }

    [Fact]
    public void TextOperationsEnforceBoundsAndAcceptZero()
    {
        Assert.Empty(Forge.Words(0));
        Assert.Empty(Forge.Sentences(0));
        Assert.Empty(Forge.Paragraphs(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => Forge.Words(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => Forge.Sentences(10_001));
        Assert.Throws<ArgumentOutOfRangeException>(() => Forge.Paragraphs(2_501));
        Assert.Throws<ArgumentOutOfRangeException>(() => Forge.Text(100_001));
        Assert.Throws<ArgumentOutOfRangeException>(() => Forge.Text(-1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => Forge.Text(2, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => Forge.Text(0, 100_001));
    }
}
