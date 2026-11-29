using System.Threading;

namespace Sunmeat.Forge.Tests;

public sealed class TimeSeriesTests
{
    [Fact]
    public void LinearSeriesHasFixedTimestampsAndExactTrend()
    {
        var start = new DateTimeOffset(2025, 1, 1, 12, 30, 0, TimeSpan.FromHours(2));
        var points = Forge.Create(42).TimeSeries(5, new ForgeTimeSeriesOptions
        {
            Start = start,
            Step = TimeSpan.FromMinutes(15),
            InitialValue = 10,
            TrendPerStep = 2.5
        });
        for (var i = 0; i < points.Count; i++)
        {
            Assert.Equal(i, points[i].Index);
            Assert.Equal(start.AddMinutes(i * 15), points[i].Timestamp);
            Assert.Equal(start.Offset, points[i].Timestamp.Offset);
            Assert.Equal(10 + 2.5 * i, points[i].ExpectedValue);
            Assert.Equal(points[i].ExpectedValue, points[i].Value.GetValueOrDefault());
            Assert.False(points[i].IsMissing);
            Assert.False(points[i].IsAnomaly);
        }
    }

    [Fact]
    public void SeasonalComponentRepeatsAndSupportsNegativeTrend()
    {
        var rows = Forge.Create(42).TimeSeries(9, new ForgeTimeSeriesOptions
        {
            InitialValue = 20,
            TrendPerStep = -1,
            SeasonalAmplitude = 5,
            SeasonalPeriod = 4
        });
        Assert.Equal(20d, rows[0].ExpectedValue, 10);
        Assert.Equal(24d, rows[1].ExpectedValue, 10);
        Assert.Equal(18d, rows[2].ExpectedValue, 10);
        Assert.Equal(12d, rows[3].ExpectedValue, 10);
        Assert.Equal(16d, rows[4].ExpectedValue, 10);
        Assert.Equal(12d, rows[8].ExpectedValue, 10);
    }

    [Fact]
    public void MissingAndAnomalyFlagsDescribeGeneratedObservations()
    {
        var forge = Forge.Create(42);
        var policy = new ForgeTimeSeriesOptions { InitialValue = 100, AnomalyProbability = 1, AnomalyMagnitude = 25 };
        Assert.All(forge.TimeSeries(20, policy), point =>
        {
            Assert.True(point.IsAnomaly);
            Assert.False(point.IsMissing);
            Assert.Equal(25d, Math.Abs(point.Value.GetValueOrDefault() - point.ExpectedValue));
        });
        Assert.All(forge.TimeSeries(20, policy with { MissingProbability = 1 }), point =>
        {
            Assert.True(point.IsMissing);
            Assert.Null(point.Value);
            Assert.False(point.IsAnomaly);
            Assert.Equal(100d, point.ExpectedValue);
        });
        var mixed = Forge.Create(42).TimeSeries(2000, policy with { MissingProbability = .2, AnomalyProbability = .3 });
        Assert.InRange(mixed.Count(point => point.IsMissing), 300, 500);
        Assert.InRange(mixed.Count(point => point.IsAnomaly), 350, 650);
        Assert.DoesNotContain(mixed, point => point.IsMissing && point.IsAnomaly);
    }

    [Fact]
    public void StreamsAreRepeatableAndNoiseHasReasonableSampleMean()
    {
        var options = new ForgeTimeSeriesOptions { NoiseStandardDeviation = 2, InitialValue = 50 };
        var stream = Forge.Create(42).StreamTimeSeries(5000, options);
        var points = stream.ToArray();
        Assert.Equal(points, stream.ToArray());
        Assert.Equal(points, Forge.Create(42).TimeSeries(5000, options).ToArray());
        Assert.InRange(points.Average(point => point.Value.GetValueOrDefault()), 49.85, 50.15);
        Assert.Contains(points, point => point.Value != point.ExpectedValue);
    }

    [Fact]
    public void BoundsCancellationAndOverflowAreChecked()
    {
        var forge = Forge.Create(new ForgeOptions { Seed = 42, MaxRows = 3, ReferenceDate = new DateOnly(2025, 6, 1) });
        Assert.Equal(new DateTimeOffset(2025, 6, 1, 0, 0, 0, TimeSpan.Zero), forge.TimeSeries(1)[0].Timestamp);
        Assert.Empty(forge.TimeSeries(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => forge.StreamTimeSeries(4));
        Assert.Throws<ArgumentOutOfRangeException>(() => forge.StreamTimeSeries(1, new ForgeTimeSeriesOptions { Step = TimeSpan.Zero }));
        Assert.Throws<ArgumentOutOfRangeException>(() => forge.StreamTimeSeries(1, new ForgeTimeSeriesOptions { SeasonalPeriod = 1 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => forge.StreamTimeSeries(1, new ForgeTimeSeriesOptions { MissingProbability = double.NaN }));
        Assert.Throws<ArgumentOutOfRangeException>(() => forge.StreamTimeSeries(1, new ForgeTimeSeriesOptions { AnomalyProbability = 1, AnomalyMagnitude = 0 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => forge.StreamTimeSeries(2, new ForgeTimeSeriesOptions { Start = DateTimeOffset.MaxValue }));
        Assert.Equal("FORGE_SERIES_VALUE", Assert.Throws<ForgeException>(() =>
            forge.TimeSeries(2, new ForgeTimeSeriesOptions { InitialValue = double.MaxValue, TrendPerStep = double.MaxValue })).Code);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        Assert.Throws<OperationCanceledException>(() => forge.TimeSeries(1, cancellationToken: cancellation.Token));
    }
}
