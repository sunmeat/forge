# Offline previews and Playground captures

[Українська](uk/html-reports.md) · [README](../README.md)

`ForgeExport.HtmlPreview` produces an offline, escaped preview of up to 100 fixture rows. Run `dotnet run --project samples/Forge.Playground -- --examples reports` to create a sample report and the data used in these captures.

![Interactive console](screenshots/console-demo.png)

![Locale examples](screenshots/localization.png)

![Generated object](screenshots/object-generation.png)

![Related customer and order rows](screenshots/related-dataset.png)

![Offline HTML preview](screenshots/html-report.png)

![Sampled normal distribution](screenshots/distributions.png)

## Dataset profiling and full HTML reports

```csharp
using Sunmeat.Forge;

var dataset = Forge.Create(42, "uk-UA").Scenarios().ECommerce();
var statistics = ForgeExport.Analyze(dataset);
var html = ForgeExport.HtmlReport(statistics, "E-commerce quality report");
File.WriteAllText("report.html", html);

var series = Forge.Create(42).StreamTimeSeries(1000);
var seriesHtml = ForgeExport.HtmlReport(series, "Time series");
```

`ForgeExport.Analyze(rows)` or `Analyze(dataset)` computes a typed ForgeReport in one enumeration, using the same JSON serialization policy as exports (including ForgeIgnore). Each top-level column tracks present, null, absent and empty-string counts, finite numeric count/min/max/mean, distinct non-null short JSON representations, and up to five most frequent retained values. Missing means null or absent; empty strings are counted separately. Nested objects and arrays are treated as JSON values rather than recursively flattened. Distinct counts are exact only when DistinctIsLowerBound is false; values over 512 UTF-16 units or beyond the retained distinct budget are not added, while counts for retained values remain exact. Numeric statistics use double precision and skip numbers outside the finite double range. Nonfinite CLR values that the existing JSON serializer rejects remain unsupported.

Histograms contain up to eight buckets over the first NumericSampleSize finite observations per column, not a random sample or full distribution. Preview cells are truncated to 512 UTF-16 units plus an ellipsis. Empty input has no inferred columns. Default bounds are one million total rows, 128 columns per table, 10 preview rows, 256 distinct values and 512 numeric samples per column; configurable through ForgeReportOptions. Exceeding row, column or dataset table limits fails explicitly. Cancellation is supported during analysis. The HTML report is self-contained with encoded content, a restrictive CSP, dark/light theme, responsive tables, frequency bars and expandable previews. It has no scripts, network requests or external assets. Statistics can also be serialized by the caller. The legacy HtmlPreview remains unchanged.
