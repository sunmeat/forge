# Synthetic time series

[Українська](uk/time-series.md) · [README](../README.md)

```csharp
using Sunmeat.Forge;

var forge = Forge.Create(42);
var readings = forge.StreamTimeSeries(365, new ForgeTimeSeriesOptions
{
    Start = new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero),
    Step = TimeSpan.FromDays(1),
    InitialValue = 100,
    TrendPerStep = 0.2,
    SeasonalPeriod = 7,
    SeasonalAmplitude = 10,
    NoiseStandardDeviation = 2,
    AnomalyProbability = 0.03,
    AnomalyMagnitude = 25,
    MissingProbability = 0.02
});
foreach (var point in readings.Take(5)) Console.WriteLine(point);
```

Use `Forge.TimeSeries` or `forge.TimeSeries` for a list, and `StreamTimeSeries` for lazy iteration with constant generation memory. Both accept a row count, options and cancellation token. Timestamps start at the supplied instant or the generator reference date at midnight UTC, preserve the fixed offset and advance by a positive TimeSpan. This is elapsed-time sampling, not a calendar or daylight-saving recurrence.

The expected value at zero-based index i is InitialValue + TrendPerStep * i + SeasonalAmplitude * sin(2π * (i mod SeasonalPeriod) / SeasonalPeriod). Noise is independent Gaussian noise with the configured standard deviation. Missing observations retain their timestamp and expected value, but Value is null. Among nonmissing observations, anomalies occur with the specified probability and add or subtract AnomalyMagnitude with equal probability. IsAnomaly describes injected anomalies, not statistically detected outliers. Probabilities describe independent draws, not exact counts. There is no hidden clipping, autocorrelation, calendar-aware seasonality or real market/sensor model.

Options are immutable records. A stream reserves one operation seed and repeats for the same generator configuration. Floating-point values can vary slightly across runtimes. Counts obey MaxRows; invalid settings and timestamp overflow fail before iteration, and nonfinite calculated values produce FORGE_SERIES_VALUE. Existing ForgeExport methods can export the observation records. Missing values serialize as null or the format's documented representation.
