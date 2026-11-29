using System.Collections;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Sunmeat.Forge;

/// <summary>Limits the size and retained samples of a dataset analysis.</summary>
public sealed record ForgeReportOptions
{
    /// <summary>Maximum total rows processed; exceeding the limit fails rather than silently truncating analysis.</summary>
    public int MaxRows { get; init; } = 1_000_000;
    /// <summary>Maximum distinct top-level columns per table.</summary>
    public int MaxColumns { get; init; } = 128;
    /// <summary>Number of preview rows retained per table.</summary>
    public int PreviewRows { get; init; } = 10;
    /// <summary>Maximum number of distinct short JSON values retained per column.</summary>
    public int DistinctLimit { get; init; } = 256;
    /// <summary>Maximum number of finite numeric observations retained for each histogram.</summary>
    public int NumericSampleSize { get; init; } = 512;

    internal void Validate()
    {
        ArgumentOutOfRangeException.ThrowIfNegative(MaxRows);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(MaxRows, 10_000_000);
        ArgumentOutOfRangeException.ThrowIfLessThan(MaxColumns, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(MaxColumns, 128);
        ArgumentOutOfRangeException.ThrowIfNegative(PreviewRows);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(PreviewRows, 100);
        ArgumentOutOfRangeException.ThrowIfNegative(DistinctLimit);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(DistinctLimit, 256);
        ArgumentOutOfRangeException.ThrowIfNegative(NumericSampleSize);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(NumericSampleSize, 4096);
    }
}

/// <summary>A retained categorical value and its occurrence count.</summary>
public sealed record ForgeValueFrequency(string JsonValue, long Count);

/// <summary>A numeric histogram bucket for a retained prefix sample.</summary>
public sealed record ForgeHistogramBin(double Minimum, double Maximum, int Count);

/// <summary>Descriptive statistics for a top-level serialized column.</summary>
public sealed record ForgeColumnStatistics(string Name, long PresentCount, long NullCount, long AbsentCount, long EmptyStringCount,
    int DistinctCount, bool DistinctIsLowerBound, long NumericCount, double? Minimum, double? Maximum, double? Mean,
    int HistogramSampleCount, IReadOnlyList<ForgeHistogramBin> Histogram, IReadOnlyList<ForgeValueFrequency> TopValues)
{
    /// <summary>Number of explicit nulls and absent fields.</summary>
    public long MissingCount => NullCount + AbsentCount;
}

/// <summary>Statistics and a bounded text preview for one table.</summary>
public sealed record ForgeTableStatistics(string Name, long RowCount, IReadOnlyList<ForgeColumnStatistics> Columns,
    IReadOnlyList<IReadOnlyDictionary<string, string>> Preview);

/// <summary>Statistics for one or more analyzed tables.</summary>
public sealed record ForgeReport(IReadOnlyList<ForgeTableStatistics> Tables)
{
    /// <summary>Total analyzed rows across all tables.</summary>
    public long RowCount => Tables.Sum(table => table.RowCount);
}

public static partial class ForgeExport
{
    /// <summary>Analyzes serialized rows in one pass with bounded retained samples.</summary>
    public static ForgeReport Analyze<T>(IEnumerable<T> rows, ForgeReportOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(rows);
        var policy = options ?? new ForgeReportOptions();
        policy.Validate();
        var table = AnalyzeTable(typeof(T).Name, rows.Select(row => JsonSerializer.SerializeToElement(row, JsonOptions)), policy, cancellationToken);
        return new ForgeReport(Array.AsReadOnly(new[] { table }));
    }

    /// <summary>Analyzes every table of a materialized dataset with one combined row budget.</summary>
    public static ForgeReport Analyze(ForgeDataset dataset, ForgeReportOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dataset);
        var policy = options ?? new ForgeReportOptions();
        policy.Validate();
        cancellationToken.ThrowIfCancellationRequested();
        if (dataset.ReportTables.Count > 128) throw new ForgeException("FORGE_REPORT_LIMIT", "$", "The dataset exceeds the report table limit.");
        var tables = new List<ForgeTableStatistics>();
        var remaining = policy.MaxRows;
        foreach (var entry in dataset.ReportTables)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var elements = ((IEnumerable)entry.Value).Cast<object?>().Select(row => JsonSerializer.SerializeToElement(row, entry.Key, JsonOptions));
            var table = AnalyzeTable(entry.Key.FullName ?? entry.Key.Name, elements, policy with { MaxRows = remaining }, cancellationToken);
            remaining -= checked((int)table.RowCount);
            tables.Add(table);
        }
        return new ForgeReport(tables.AsReadOnly());
    }

    /// <summary>Creates a standalone accessible HTML report for serialized rows.</summary>
    public static string HtmlReport<T>(IEnumerable<T> rows, string title, ForgeReportOptions? options = null, CancellationToken cancellationToken = default) =>
        HtmlReport(Analyze(rows, options, cancellationToken), title);

    /// <summary>Creates a standalone HTML report for all tables of a dataset.</summary>
    public static string HtmlReport(ForgeDataset dataset, string title, ForgeReportOptions? options = null, CancellationToken cancellationToken = default) =>
        HtmlReport(Analyze(dataset, options, cancellationToken), title);

    /// <summary>Renders previously collected statistics without re-enumerating the source.</summary>
    public static string HtmlReport(ForgeReport report, string title)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(title);
        var html = new StringBuilder("""
            <!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
            <meta http-equiv="Content-Security-Policy" content="default-src 'none'; style-src 'unsafe-inline'; base-uri 'none'; form-action 'none'">
            <title>
            """);
        html.Append(H(title)).Append("""
            </title><style>
            :root{color-scheme:light dark;--bg:#f4f7fb;--panel:#fff;--ink:#18253b;--muted:#53627a;--line:#dbe3ef;--accent:#5b4cd6}
            @media(prefers-color-scheme:dark){:root{--bg:#111827;--panel:#1f2937;--ink:#eef2ff;--muted:#b6c2d5;--line:#38465a;--accent:#a99cff}}
            *{box-sizing:border-box}body{margin:0;background:var(--bg);color:var(--ink);font:15px/1.6 system-ui,sans-serif}main{max-width:1200px;margin:auto;padding:32px 18px}h1,h2,h3{line-height:1.25;overflow-wrap:anywhere}h1{font-size:clamp(1.8rem,4vw,3rem);margin:8px 0}header,section,article{background:var(--panel);border:1px solid var(--line);border-radius:16px;padding:20px;margin:16px 0}header{border-top:5px solid var(--accent)}.kpis{display:flex;gap:28px;flex-wrap:wrap}.kpis strong{display:block;font-size:1.65rem;color:var(--accent)}.muted,small{color:var(--muted)}.scroll{overflow:auto}table{border-collapse:collapse;width:100%;text-align:left}th,td{border-bottom:1px solid var(--line);padding:9px;vertical-align:top;overflow-wrap:anywhere}th{font-weight:650}td{min-width:75px}code{white-space:pre-wrap;overflow-wrap:anywhere}.cards{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,300px),1fr));gap:12px}.cards article{margin:0;padding:14px}.bar{display:grid;grid-template-columns:minmax(100px,1fr) minmax(60px,1fr) auto;gap:9px;align-items:center}progress{width:100%;accent-color:var(--accent)}details{margin-top:18px}summary{cursor:pointer;font-weight:650}footer{color:var(--muted);margin-top:24px}
            </style></head><body><main><header><small>SUNMEAT FORGE / DATA PROFILE</small><h1>
            """).Append(H(title)).Append("</h1><div class=\"kpis\"><div><small>Rows analyzed</small><strong>")
            .Append(N(report.RowCount)).Append("</strong></div><div><small>Tables</small><strong>").Append(N(report.Tables.Count))
            .Append("</strong></div></div><p class=\"muted\">Descriptive statistics for synthetic fixture data. Histograms use a bounded prefix sample.</p></header>");
        foreach (var table in report.Tables)
        {
            html.Append("<section><h2>").Append(H(table.Name)).Append("</h2><p class=\"muted\">").Append(N(table.RowCount))
                .Append(" rows · ").Append(N(table.Columns.Count)).Append(" columns</p><div class=\"scroll\"><table><thead><tr><th>Column</th><th>Missing</th><th>Empty strings</th><th>Distinct</th><th>Numeric count</th><th>Min</th><th>Max</th><th>Mean</th></tr></thead><tbody>");
            foreach (var column in table.Columns)
            {
                html.Append("<tr><th scope=\"row\">").Append(H(column.Name)).Append("</th><td>").Append(N(column.MissingCount))
                    .Append(" (").Append(table.RowCount == 0 ? "0" : (100d * column.MissingCount / table.RowCount).ToString("0.0", CultureInfo.InvariantCulture))
                    .Append("%)</td><td>").Append(N(column.EmptyStringCount)).Append("</td><td>")
                    .Append(column.DistinctIsLowerBound ? "≥" : "").Append(N(column.DistinctCount)).Append("</td><td>")
                    .Append(N(column.NumericCount)).Append("</td><td>").Append(F(column.Minimum)).Append("</td><td>").Append(F(column.Maximum))
                    .Append("</td><td>").Append(F(column.Mean)).Append("</td></tr>");
            }
            html.Append("</tbody></table></div><div class=\"cards\">");
            foreach (var column in table.Columns)
            {
                if (column.Histogram.Count == 0 && column.TopValues.Count == 0) continue;
                html.Append("<article><h3>").Append(H(column.Name)).Append("</h3>");
                if (column.Histogram.Count > 0)
                {
                    html.Append("<p>Numeric histogram · first ").Append(N(column.HistogramSampleCount)).Append(" finite values</p>");
                    var max = Math.Max(1, column.Histogram.Max(bin => bin.Count));
                    foreach (var bin in column.Histogram)
                        Bar(F(bin.Minimum) + " – " + F(bin.Maximum), bin.Count, max);
                }
                if (column.TopValues.Count > 0)
                {
                    html.Append("<p>Top retained values").Append(column.DistinctIsLowerBound ? " (partial)" : "").Append("</p>");
                    var max = Math.Max(1, column.TopValues.Max(value => value.Count));
                    foreach (var value in column.TopValues) Bar(value.JsonValue, value.Count, max);
                }
                html.Append("</article>");
            }
            html.Append("</div><details><summary>Preview (").Append(N(table.Preview.Count)).Append(" rows)</summary><div class=\"scroll\"><table><thead><tr>");
            foreach (var column in table.Columns) html.Append("<th>").Append(H(column.Name)).Append("</th>");
            html.Append("</tr></thead><tbody>");
            foreach (var row in table.Preview)
            {
                html.Append("<tr>");
                foreach (var column in table.Columns)
                    html.Append("<td><code>").Append(row.TryGetValue(column.Name, out var cell) ? H(cell) : "—").Append("</code></td>");
                html.Append("</tr>");
            }
            html.Append("</tbody></table></div></details></section>");
        }
        return html.Append("<footer>Generated offline by Sunmeat.Forge · No external resources or scripts.</footer></main></body></html>").ToString();

        void Bar(string label, long value, long maximum) =>
            html.Append("<div class=\"bar\"><code>").Append(H(label)).Append("</code><progress aria-label=\"Frequency\" value=\"")
                .Append(N(value)).Append("\" max=\"").Append(N(maximum)).Append("\"></progress><span>").Append(N(value)).Append("</span></div>");
    }

    private static string H(string value) => HtmlEncoder.Default.Encode(value);
    private static string N(long value) => value.ToString(CultureInfo.InvariantCulture);
    private static string F(double? value) => value?.ToString("G6", CultureInfo.InvariantCulture) ?? "—";

    private static ForgeTableStatistics AnalyzeTable(string name, IEnumerable<JsonElement> rows, ForgeReportOptions policy, CancellationToken token)
    {
        var columns = new Dictionary<string, ColumnAccumulator>(StringComparer.Ordinal);
        var preview = new List<IReadOnlyDictionary<string, string>>();
        long count = 0;
        token.ThrowIfCancellationRequested();
        using var iterator = rows.GetEnumerator();
        while (true)
        {
            token.ThrowIfCancellationRequested();
            if (!iterator.MoveNext()) break;
            if (count >= policy.MaxRows) throw new ForgeException("FORGE_REPORT_LIMIT", "$", "The report exceeds the row limit.");
            var row = iterator.Current;
            var sample = preview.Count < policy.PreviewRows ? new Dictionary<string, string>(StringComparer.Ordinal) : null;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            if (row.ValueKind == JsonValueKind.Object)
            {
                foreach (var property in row.EnumerateObject()) Add(property.Name, property.Value);
            }
            else Add("Value", row);
            if (sample is not null) preview.Add(new ReadOnlyDictionary<string, string>(sample));
            count++;

            void Add(string column, JsonElement cell)
            {
                token.ThrowIfCancellationRequested();
                if (!seen.Add(column)) throw new ForgeException("FORGE_REPORT_COLUMN", "$", "A serialized row contains duplicate column names.");
                if (!columns.TryGetValue(column, out var stats))
                {
                    if (columns.Count >= policy.MaxColumns) throw new ForgeException("FORGE_REPORT_LIMIT", "$", "The report exceeds the column limit.");
                    stats = new ColumnAccumulator(column, policy);
                    columns.Add(column, stats);
                }
                stats.Add(cell, sample);
            }
        }
        return new ForgeTableStatistics(name, count, Array.AsReadOnly(columns.Values.OrderBy(x => x.Name, StringComparer.Ordinal)
            .Select(x => x.Finish(count)).ToArray()), preview.AsReadOnly());
    }

    private sealed class ColumnAccumulator(string name, ForgeReportOptions policy)
    {
        private readonly Dictionary<string, long> frequencies = new(StringComparer.Ordinal);
        private readonly List<double> numbers = [];
        private long present, nulls, empty, numeric;
        private double min, max, mean;
        private bool limited;
        internal string Name { get; } = name;

        internal void Add(JsonElement cell, Dictionary<string, string>? preview)
        {
            present++;
            var raw = cell.GetRawText();
            if (preview is not null) preview[Name] = raw.Length <= 512 ? raw : raw[..512] + "…";
            if (cell.ValueKind == JsonValueKind.Null) { nulls++; return; }
            if (cell.ValueKind == JsonValueKind.String && cell.GetString()!.Length == 0) empty++;
            if (raw.Length > 512) limited = true;
            else if (frequencies.TryGetValue(raw, out var frequency)) frequencies[raw] = frequency + 1;
            else if (frequencies.Count < policy.DistinctLimit) frequencies.Add(raw, 1);
            else limited = true;
            if (cell.ValueKind != JsonValueKind.Number || !cell.TryGetDouble(out var value) || !double.IsFinite(value)) return;
            numeric++;
            if (numeric == 1) min = max = mean = value;
            else
            {
                min = Math.Min(min, value);
                max = Math.Max(max, value);
                mean = Math.Sign(mean) == Math.Sign(value) ? mean + (value - mean) / numeric :
                    mean * ((numeric - 1d) / numeric) + value / numeric;
            }
            if (numbers.Count < policy.NumericSampleSize) numbers.Add(value);
        }

        internal ForgeColumnStatistics Finish(long rows) => new(Name, present, nulls, rows - present, empty, frequencies.Count, limited, numeric,
            numeric == 0 ? null : min, numeric == 0 ? null : max, numeric == 0 ? null : mean, numbers.Count,
            Array.AsReadOnly(Histogram()), Array.AsReadOnly(frequencies.OrderByDescending(pair => pair.Value).ThenBy(pair => pair.Key, StringComparer.Ordinal)
                .Take(5).Select(pair => new ForgeValueFrequency(pair.Key, pair.Value)).ToArray()));

        private ForgeHistogramBin[] Histogram()
        {
            if (numbers.Count == 0) return [];
            var low = numbers.Min();
            var high = numbers.Max();
            if (low == high) return [new ForgeHistogramBin(low, high, numbers.Count)];
            const int bins = 8;
            var counts = new int[bins];
            var scale = Math.Max(Math.Abs(low), Math.Abs(high));
            var lower = low / scale;
            var upper = high / scale;
            // Adjacent huge values can become identical after scaling; use one bucket in that case.
            if (lower == upper) return [new ForgeHistogramBin(low, high, numbers.Count)];
            foreach (var number in numbers)
            {
                var index = (int)((number / scale - lower) / (upper - lower) * bins);
                counts[Math.Clamp(index, 0, bins - 1)]++;
            }
            return Enumerable.Range(0, bins).Select(i => new ForgeHistogramBin(
                i == 0 ? low : Boundary(i), i == bins - 1 ? high : Boundary(i + 1), counts[i])).ToArray();

            double Boundary(int index)
            {
                var part = index / (double)bins;
                return low * (1 - part) + high * part;
            }
        }
    }
}
