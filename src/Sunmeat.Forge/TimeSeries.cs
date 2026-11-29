namespace Sunmeat.Forge;

/// <summary>Defines a synthetic time series with a fixed interval, trend, seasonality and optional disturbances.</summary>
public sealed record ForgeTimeSeriesOptions
{
    /// <summary>First timestamp. Defaults to midnight UTC on the generator reference date.</summary>
    public DateTimeOffset? Start { get; init; }
    /// <summary>Positive fixed interval between observations.</summary>
    public TimeSpan Step { get; init; } = TimeSpan.FromDays(1);
    /// <summary>Expected value at index zero, before seasonal variation.</summary>
    public double InitialValue { get; init; } = 100;
    /// <summary>Linear change in the expected value per observation, not per unit of clock time.</summary>
    public double TrendPerStep { get; init; }
    /// <summary>Nonnegative amplitude of a sinusoidal seasonal component.</summary>
    public double SeasonalAmplitude { get; init; }
    /// <summary>Number of observations in a seasonal cycle, at least two.</summary>
    public int SeasonalPeriod { get; init; } = 7;
    /// <summary>Nonnegative standard deviation of independent Gaussian noise.</summary>
    public double NoiseStandardDeviation { get; init; }
    /// <summary>Probability of an anomaly among nonmissing observations.</summary>
    public double AnomalyProbability { get; init; }
    /// <summary>Positive or negative anomaly displacement has this nonnegative magnitude.</summary>
    public double AnomalyMagnitude { get; init; } = 10;
    /// <summary>Probability of an observation having no measured value.</summary>
    public double MissingProbability { get; init; }

    internal DateTimeOffset Validate(ForgeOptions generatorOptions, int count)
    {
        if (Step <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(Step));
        if (!double.IsFinite(InitialValue)) throw new ArgumentOutOfRangeException(nameof(InitialValue));
        if (!double.IsFinite(TrendPerStep)) throw new ArgumentOutOfRangeException(nameof(TrendPerStep));
        if (!double.IsFinite(SeasonalAmplitude) || SeasonalAmplitude < 0) throw new ArgumentOutOfRangeException(nameof(SeasonalAmplitude));
        if (SeasonalPeriod < 2) throw new ArgumentOutOfRangeException(nameof(SeasonalPeriod));
        if (!double.IsFinite(NoiseStandardDeviation) || NoiseStandardDeviation < 0) throw new ArgumentOutOfRangeException(nameof(NoiseStandardDeviation));
        if (!(AnomalyProbability >= 0 && AnomalyProbability <= 1)) throw new ArgumentOutOfRangeException(nameof(AnomalyProbability));
        if (!double.IsFinite(AnomalyMagnitude) || AnomalyMagnitude < 0 || AnomalyProbability > 0 && AnomalyMagnitude == 0)
            throw new ArgumentOutOfRangeException(nameof(AnomalyMagnitude));
        if (!(MissingProbability >= 0 && MissingProbability <= 1)) throw new ArgumentOutOfRangeException(nameof(MissingProbability));
        var start = Start ?? new DateTimeOffset(generatorOptions.ReferenceDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        if (count > 1)
        {
            try { _ = start.AddTicks(checked(Step.Ticks * (count - 1L))); }
            catch (OverflowException) { throw new ArgumentOutOfRangeException(nameof(Step), "The requested series exceeds the timestamp range."); }
            catch (ArgumentOutOfRangeException) { throw new ArgumentOutOfRangeException(nameof(Step), "The requested series exceeds the timestamp range."); }
        }
        return start;
    }
}

/// <summary>A timestamped synthetic observation and its known expected value.</summary>
public sealed record ForgeTimePoint(int Index, DateTimeOffset Timestamp, double? Value, double ExpectedValue, bool IsAnomaly)
{
    /// <summary>Whether the observation is missing while its timestamp remains present.</summary>
    public bool IsMissing => Value is null;
}

public static partial class Forge
{
    /// <summary>Materializes a bounded synthetic time series.</summary>
    public static List<ForgeTimePoint> TimeSeries(int count, ForgeTimeSeriesOptions? options = null, CancellationToken cancellationToken = default) =>
        Shared.TimeSeries(count, options, cancellationToken);

    /// <summary>Reserves a repeatable lazy time series.</summary>
    public static IEnumerable<ForgeTimePoint> StreamTimeSeries(int count, ForgeTimeSeriesOptions? options = null, CancellationToken cancellationToken = default) =>
        Shared.StreamTimeSeries(count, options, cancellationToken);
}

public sealed partial class ForgeGenerator
{
    /// <summary>Materializes a bounded synthetic time series using this generator's seed.</summary>
    public List<ForgeTimePoint> TimeSeries(int count, ForgeTimeSeriesOptions? options = null, CancellationToken cancellationToken = default) =>
        StreamTimeSeries(count, options, cancellationToken).ToList();

    /// <summary>Reserves a repeatable lazy time series with constant generation memory.</summary>
    public IEnumerable<ForgeTimePoint> StreamTimeSeries(int count, ForgeTimeSeriesOptions? options = null, CancellationToken cancellationToken = default)
    {
        CheckCount(count);
        var policy = options ?? new ForgeTimeSeriesOptions();
        var start = policy.Validate(Options, count);
        var operationSeed = Reserve();
        return ReadPoints();

        IEnumerable<ForgeTimePoint> ReadPoints()
        {
            for (var index = 0; index < count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var row = Context(operationSeed, index);
                var timestamp = start.AddTicks(checked(policy.Step.Ticks * (long)index));
                var phase = 2 * Math.PI * (index % policy.SeasonalPeriod) / policy.SeasonalPeriod;
                var expected = CheckFinite(policy.InitialValue + policy.TrendPerStep * index + policy.SeasonalAmplitude * Math.Sin(phase));
                if (policy.MissingProbability > 0 && row.Bool(policy.MissingProbability))
                {
                    yield return new ForgeTimePoint(index, timestamp, null, expected, false);
                    continue;
                }

                var noise = policy.NoiseStandardDeviation == 0 ? 0 : row.Normal(0, policy.NoiseStandardDeviation);
                var anomaly = policy.AnomalyProbability > 0 && row.Bool(policy.AnomalyProbability);
                var displacement = anomaly ? (row.Bool() ? policy.AnomalyMagnitude : -policy.AnomalyMagnitude) : 0;
                var value = CheckFinite(expected + noise + displacement);
                yield return new ForgeTimePoint(index, timestamp, value, expected, anomaly);
            }
        }
    }

    private static double CheckFinite(double value) => double.IsFinite(value) ? value :
        throw new ForgeException("FORGE_SERIES_VALUE", "$", "The time series value exceeds the finite double range.");
}
