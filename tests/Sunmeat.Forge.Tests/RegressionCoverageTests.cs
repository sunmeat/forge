using System.Text.Json;
using static Sunmeat.Forge.ForgeScenarios;

namespace Sunmeat.Forge.Tests;

public sealed class RegressionCoverageTests
{
    [Fact]
    public void DisabledRetentionKeepsExactMissingAndNumericCounters()
    {
        var report = ForgeExport.Analyze(new int?[] { 1, null, 3 },
            new ForgeReportOptions { PreviewRows = 0, DistinctLimit = 0, NumericSampleSize = 0 });
        var table = Assert.Single(report.Tables);
        var column = Assert.Single(table.Columns);
        Assert.Equal(1, column.MissingCount);
        Assert.Equal(2, column.NumericCount);
        Assert.Equal(2d, column.Mean);
        Assert.True(column.DistinctIsLowerBound);
        Assert.Empty(column.TopValues);
        Assert.Empty(column.Histogram);
        Assert.Empty(table.Preview);
    }

    [Fact]
    public void ScenarioReportsCanBeReusedWithoutRegeneration()
    {
        var dataset = Forge.Create(42).Scenarios().Cinema(2, 1, 2, 6, 3);
        var report = ForgeExport.Analyze(dataset);
        Assert.Equal(11, report.RowCount);
        Assert.Equal(4, report.Tables.Count);
        Assert.Equal(ForgeExport.HtmlReport(report, "Cinema"), ForgeExport.HtmlReport(report, "Cinema"));
        Assert.Contains(nameof(CinemaTicket), JsonSerializer.Serialize(report), StringComparison.Ordinal);
    }

    [Fact]
    public void ConstantSeriesAndExtremeTimestampHaveDefinedBehavior()
    {
        var series = Forge.Create(42).TimeSeries(1, new ForgeTimeSeriesOptions
        {
            Start = DateTimeOffset.MaxValue,
            InitialValue = -5
        });
        var point = Assert.Single(series);
        Assert.Equal(DateTimeOffset.MaxValue, point.Timestamp);
        Assert.Equal(-5d, point.Value);
        Assert.False(point.IsAnomaly);
        var histogram = Assert.Single(Assert.Single(Assert.Single(ForgeExport.Analyze(new[] { 5, 5, 5 }).Tables).Columns).Histogram);
        Assert.Equal(3, histogram.Count);
        Assert.Equal(5d, histogram.Minimum);
        Assert.Equal(5d, histogram.Maximum);
    }
}
