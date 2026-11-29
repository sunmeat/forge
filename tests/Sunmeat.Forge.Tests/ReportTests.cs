using System.Text.Json;
using static Sunmeat.Forge.ForgeScenarios;

namespace Sunmeat.Forge.Tests;

public sealed class ReportTests
{
    [Fact]
    public void NumericAndMissingStatisticsAreComputedInOnePass()
    {
        var enumerations = 0;
        IEnumerable<Dictionary<string, object?>> Rows()
        {
            enumerations++;
            yield return new() { ["Amount"] = 10, ["Note"] = "" };
            yield return new() { ["Amount"] = 20, ["Note"] = null };
            yield return new() { ["Amount"] = 30 };
            yield return new() { ["Amount"] = null, ["Note"] = "A" };
        }
        var report = ForgeExport.Analyze(Rows());
        Assert.Equal(1, enumerations);
        Assert.Equal(4, report.RowCount);
        var table = Assert.Single(report.Tables);
        var amount = Assert.Single(table.Columns, column => column.Name == "Amount");
        Assert.Equal(3, amount.NumericCount);
        Assert.Equal(10d, amount.Minimum);
        Assert.Equal(30d, amount.Maximum);
        Assert.Equal(20d, amount.Mean);
        Assert.Equal(3, amount.Histogram.Sum(bin => bin.Count));
        var note = Assert.Single(table.Columns, column => column.Name == "Note");
        Assert.Equal(1, note.NullCount);
        Assert.Equal(1, note.AbsentCount);
        Assert.Equal(2, note.MissingCount);
        Assert.Equal(1, note.EmptyStringCount);
        Assert.Equal(2, note.DistinctCount);
        Assert.False(note.DistinctIsLowerBound);
        Assert.Equal(4, table.Preview.Count);
    }

    [Fact]
    public void RetentionLimitsAreExplicitAndDoNotAffectRowCounts()
    {
        var report = ForgeExport.Analyze(new[] { "a", "b", "a", "c", new string('x', 600) },
            new ForgeReportOptions { DistinctLimit = 2, PreviewRows = 2 });
        var table = Assert.Single(report.Tables);
        var column = Assert.Single(table.Columns);
        Assert.Equal(5, table.RowCount);
        Assert.Equal(2, table.Preview.Count);
        Assert.Equal(2, column.DistinctCount);
        Assert.True(column.DistinctIsLowerBound);
        Assert.Equal(2, column.TopValues[0].Count);
        var sample = Assert.Single(Assert.Single(ForgeExport.Analyze(Enumerable.Range(0, 100),
            new ForgeReportOptions { NumericSampleSize = 10 }).Tables).Columns);
        Assert.Equal(100, sample.NumericCount);
        Assert.Equal(10, sample.HistogramSampleCount);
        Assert.Equal(10, sample.Histogram.Sum(bin => bin.Count));
        Assert.Equal(99d, sample.Maximum);
    }

    [Fact]
    public void HtmlIsOfflineEncodedAndHonorsIgnoredMembers()
    {
        var report = ForgeExport.Analyze(new[] { new Sensitive("<script>alert(1)</script>", "private-secret") });
        var html = ForgeExport.HtmlReport(report, "<img src=x onerror=alert(1)>");
        Assert.Contains("&lt;img", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<script>", html, StringComparison.Ordinal);
        Assert.DoesNotContain("private-secret", html, StringComparison.Ordinal);
        Assert.DoesNotContain(nameof(Sensitive.Hidden), html, StringComparison.Ordinal);
        Assert.Contains("Content-Security-Policy", html, StringComparison.Ordinal);
        Assert.Contains("<progress", html, StringComparison.Ordinal);
        Assert.Contains("Rows analyzed", html, StringComparison.Ordinal);
    }

    [Fact]
    public void DatasetReportsIncludeAllTablesAndEnforceCombinedLimit()
    {
        var dataset = Forge.Create(42).Scenarios().ECommerce(2, 3, 4, 2);
        var report = ForgeExport.Analyze(dataset);
        Assert.Equal(17, report.RowCount);
        Assert.Equal(4, report.Tables.Count);
        Assert.Contains(report.Tables, table => table.Name.EndsWith(nameof(StoreOrder), StringComparison.Ordinal) && table.RowCount == 4);
        Assert.Contains(nameof(StoreOrder), ForgeExport.HtmlReport(dataset, "Store"), StringComparison.Ordinal);
        Assert.Equal("FORGE_REPORT_LIMIT", Assert.Throws<ForgeException>(() => ForgeExport.Analyze(dataset, new ForgeReportOptions { MaxRows = 16 })).Code);
        var json = JsonSerializer.Serialize(report);
        Assert.Contains("DistinctCount", json, StringComparison.Ordinal);
    }

    [Fact]
    public void AnalysisHandlesEmptyInputExtremeNumbersAndCancellation()
    {
        Assert.Equal(0, ForgeExport.Analyze(Array.Empty<int>()).RowCount);
        var wide = Assert.Single(Assert.Single(ForgeExport.Analyze(new[] { -double.MaxValue, double.MaxValue }).Tables).Columns);
        Assert.Equal(0d, wide.Mean);
        Assert.Equal(2, wide.Histogram.Sum(bin => bin.Count));
        Assert.Equal("FORGE_REPORT_LIMIT", Assert.Throws<ForgeException>(() => ForgeExport.Analyze(new[] { 1, 2 }, new ForgeReportOptions { MaxRows = 1 })).Code);
        Assert.Equal("FORGE_REPORT_LIMIT", Assert.Throws<ForgeException>(() => ForgeExport.Analyze(new[] { new { A = 1, B = 2 } }, new ForgeReportOptions { MaxColumns = 1 })).Code);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        Assert.Throws<OperationCanceledException>(() => ForgeExport.Analyze(new[] { 1 }, cancellationToken: cancellation.Token));
        Assert.Throws<ArgumentOutOfRangeException>(() => ForgeExport.Analyze(new[] { 1 }, new ForgeReportOptions { PreviewRows = 101 }));
    }

    public sealed record Sensitive(string Text, [property: ForgeIgnore] string Hidden);
}
