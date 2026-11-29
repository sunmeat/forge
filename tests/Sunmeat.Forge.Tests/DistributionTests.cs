namespace Sunmeat.Forge.Tests;

public sealed class DistributionTests
{
    [Fact]
    public void FixedSeedDistributionParametersHaveExpectedSampleMeans()
    {
        var rows = Forge.Create(231).Sample(row => Enumerable.Range(0, 20_000).Select(_ => new
        {
            Normal = row.Normal(100, 15),
            Exponential = row.Exponential(.5),
            Binomial = row.Binomial(7, .3),
            Poisson = row.Poisson(4),
            Triangular = row.Triangular(0, 3, 9),
            LogNormal = row.LogNormal(0, .5),
            Uniform = row.Uniform(10, 40),
            Weighted = row.WeightedPick((1, 2d), (0, 8d), (100, 0d))
        }).ToArray());
        Assert.InRange(rows.Average(x => x.Normal), 99.5, 100.5);
        Assert.InRange(rows.Average(x => x.Exponential), 1.94, 2.06);
        Assert.InRange(rows.Average(x => x.Binomial), 2.05, 2.15);
        Assert.InRange(rows.Average(x => x.Poisson), 3.93, 4.07);
        Assert.InRange(rows.Average(x => x.Triangular), 3.94, 4.06);
        Assert.InRange(rows.Average(x => x.LogNormal), 1.10, 1.17);
        Assert.InRange(rows.Average(x => x.Uniform), 24.7, 25.3);
        Assert.InRange(rows.Average(x => x.Weighted), .18, .22);
    }

    [Fact]
    public void InclusiveIntegerSamplingAndInputsRespectBounds()
    {
        var forge = Forge.Create(51);
        var values = forge.Sample(row => Enumerable.Range(0, 2000).Select(_ => row.Int(-5, 5)).ToHashSet());
        Assert.Equal(Enumerable.Range(-5, 11), values.Order());
        Assert.Equal(long.MinValue, forge.Sample(x => x.Long(long.MinValue, long.MinValue)));
        Assert.Equal(long.MaxValue, forge.Sample(x => x.Long(long.MaxValue, long.MaxValue)));
        Assert.NotEqual(0, forge.Sample(x => x.Long(long.MinValue, long.MaxValue)));
        Assert.Equal(0, forge.Sample(x => x.Poisson(0)));
        Assert.Equal(0, forge.Sample(x => x.Binomial(0, 1)));
        Assert.False(forge.Sample(x => x.Bool(0)));
        Assert.True(forge.Sample(x => x.Bool(1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => forge.Sample(x => x.Normal(0, 0)));
        Assert.Throws<ArgumentOutOfRangeException>(() => forge.Sample(x => x.Exponential(double.NaN)));
        Assert.Throws<ArgumentOutOfRangeException>(() => forge.Sample(x => x.Uniform(double.NegativeInfinity, 1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => forge.Sample(x => x.Poisson(65)));
        Assert.Throws<ArgumentOutOfRangeException>(() => forge.Sample(x => x.WeightedPick(("x", 0d))));
        Assert.Throws<ArgumentOutOfRangeException>(() => forge.Sample(x => x.Binomial(10_001, .5)));
        Assert.Throws<ArgumentOutOfRangeException>(() => forge.Sample(x => x.Triangular(0, 2, 1)));
    }

    [Fact]
    public void BoundaryAndInvalidFixturesExerciseRejectingConsumers()
    {
        Assert.Contains(int.MinValue, ForgeFixtures.Integers());
        Assert.Contains("東京", ForgeFixtures.Text());
        Assert.Equal(4, ForgeFixtures.OversizedText(3).Length);
        Assert.False(int.TryParse(ForgeFixtures.OutsideInt32(), out _));
        Assert.All(ForgeFixtures.InvalidEmails(), value => Assert.False(System.Net.Mail.MailAddress.TryCreate(value, out _)));
        var day = new DateOnly(2025, 11, 22);
        Assert.Equal([day.AddDays(-1), day.AddDays(1)], ForgeFixtures.InvalidDates(day, day));
        Assert.Empty(ForgeFixtures.InvalidDates(DateOnly.MinValue, DateOnly.MaxValue));
    }
}
