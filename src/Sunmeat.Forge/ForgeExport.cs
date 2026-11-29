using System.Reflection;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using System.Text.Unicode;
using System.Xml;

namespace Sunmeat.Forge;

/// <summary>Dataset file format.</summary>
public enum ForgeFormat
{
    /// <summary>A JSON array.</summary>
    Json,
    /// <summary>One compact JSON value per line.</summary>
    JsonLines,
    /// <summary>Spreadsheet-safe CSV by default.</summary>
    Csv,
    /// <summary>A standalone XML document.</summary>
    Xml,
    /// <summary>Offline SQL INSERT statements.</summary>
    Sql
}

/// <summary>SQL dialect used for text expressions, Booleans and identifiers.</summary>
public enum ForgeSqlDialect
{
    /// <summary>SQLite.</summary>
    SQLite,
    /// <summary>Microsoft SQL Server.</summary>
    SqlServer,
    /// <summary>PostgreSQL.</summary>
    PostgreSql,
    /// <summary>MySQL or MariaDB.</summary>
    MySql
}

/// <summary>Bounds and formatting for row-by-row export.</summary>
public sealed record ForgeExportOptions
{
    /// <summary>Maximum number of rows accepted by the exporter.</summary>
    public int MaxRows { get; init; } = 1_000_000;
    /// <summary>CSV field delimiter.</summary>
    public char Delimiter { get; init; } = ',';
    /// <summary>Prefixes formula-like text with an apostrophe for spreadsheet consumers.</summary>
    public bool ProtectCsvFormulas { get; init; } = true;
    /// <summary>SQL destination table name, quoted as a single identifier.</summary>
    public string TableName { get; init; } = "FixtureRows";
    /// <summary>SQL dialect.</summary>
    public ForgeSqlDialect SqlDialect { get; init; } = ForgeSqlDialect.SQLite;
}

/// <summary>Streams fixtures to offline files and caller-managed streams.</summary>
public static partial class ForgeExport
{
    private static readonly UTF8Encoding Utf8 = new(false, true);
    private static readonly JsonSerializerOptions JsonOptions = JsonSerializerOptionsFactory();
    private static readonly JsonSerializerOptions PrettyJson = new(JsonOptions) { WriteIndented = true };

    /// <summary>Writes a UTF-8 file and replaces the destination only after a complete successful export.</summary>
    public static void Save<T>(IEnumerable<T> rows, string path, ForgeFormat? format = null, ForgeExportOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var target = Path.GetFullPath(path);
        var selected = format ?? FromExtension(target);
        var temp = Path.Combine(Path.GetDirectoryName(target)!, $".forge-{Guid.NewGuid():N}.tmp");
        try
        {
            using (var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                Write(rows, output, selected, options, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temp, target, overwrite: true);
        }
        finally { File.Delete(temp); }
    }

    /// <summary>Writes rows without buffering the dataset. The caller owns the destination stream.</summary>
    public static void Write<T>(IEnumerable<T> rows, Stream output, ForgeFormat format, ForgeExportOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(output);
        if (!output.CanWrite) throw new ArgumentException("The destination stream must be writable.", nameof(output));
        if (!Enum.IsDefined(format)) throw new ArgumentOutOfRangeException(nameof(format));
        options ??= new ForgeExportOptions();
        ArgumentOutOfRangeException.ThrowIfNegative(options.MaxRows);
        if (format == ForgeFormat.Csv && options.Delimiter is not (',' or ';' or '\t' or '|'))
            throw new ArgumentException("Use a comma, semicolon, tab or pipe as CSV delimiter.", nameof(options));
        if (format == ForgeFormat.Sql && !Enum.IsDefined(options.SqlDialect)) throw new ArgumentOutOfRangeException(nameof(options));
        cancellationToken.ThrowIfCancellationRequested();
        var bounded = Bounded(rows, options.MaxRows, cancellationToken);
        if (format == ForgeFormat.Json)
        {
            using var writer = new Utf8JsonWriter(output);
            writer.WriteStartArray();
            foreach (var row in bounded)
            {
                JsonSerializer.Serialize(writer, row, JsonOptions);
                if (writer.BytesPending >= 16_384) writer.Flush();
            }
            writer.WriteEndArray();
            return;
        }
        if (format == ForgeFormat.Xml)
        {
            using var xml = XmlWriter.Create(output, new XmlWriterSettings { Encoding = Utf8, Indent = true, CloseOutput = false, NewLineChars = "\n" });
            xml.WriteStartDocument();
            xml.WriteStartElement("rows");
            foreach (var row in bounded)
            {
                xml.WriteStartElement("row");
                WriteXml(xml, JsonSerializer.SerializeToElement(row, JsonOptions));
                xml.WriteEndElement();
            }
            xml.WriteEndElement();
            xml.WriteEndDocument();
            return;
        }
        using var stream = new StreamWriter(output, Utf8, leaveOpen: true) { NewLine = "\n" };
        if (format == ForgeFormat.JsonLines)
        {
            foreach (var row in bounded) stream.WriteLine(JsonSerializer.Serialize(row, JsonOptions));
            return;
        }
        var properties = JsonOptions.GetTypeInfo(typeof(T)).Properties.Where(x => x.ShouldSerialize is null || x.AttributeProvider is not MemberInfo member || !member.IsDefined(typeof(ForgeIgnoreAttribute), inherit: true)).Select(x => x.Name).Order(StringComparer.Ordinal).ToArray();
        if (properties.Length == 0) properties = ["Value"];
        if (format == ForgeFormat.Csv)
        {
            stream.WriteLine(string.Join(options.Delimiter, properties.Select(header => Csv(header, options, text: true))));
            foreach (var row in bounded)
            {
                var element = JsonSerializer.SerializeToElement(row, JsonOptions);
                stream.WriteLine(string.Join(options.Delimiter, properties.Select(name =>
                {
                    var cell = Find(element, name, properties.Length);
                    return Csv(Text(cell), options, cell.ValueKind is JsonValueKind.String or JsonValueKind.Object or JsonValueKind.Array);
                })));
            }
            return;
        }
        var sqlTable = Identifier(options.TableName, options.SqlDialect);
        var columns = string.Join(", ", properties.Select(name => Identifier(name, options.SqlDialect)));
        foreach (var row in bounded)
        {
            var element = JsonSerializer.SerializeToElement(row, JsonOptions);
            stream.Write($"INSERT INTO {sqlTable} ({columns}) VALUES (");
            stream.Write(string.Join(", ", properties.Select(name => Sql(Find(element, name, properties.Length), options.SqlDialect))));
            stream.WriteLine(");");
        }
    }

    /// <summary>Writes a self-contained HTML preview of up to 100 rows with encoded cell contents.</summary>
    public static string HtmlPreview<T>(IEnumerable<T> rows, string title, int limit = 10)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(title);
        ArgumentOutOfRangeException.ThrowIfNegative(limit);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(limit, 100);
        var html = new StringBuilder("<!doctype html><html lang=\"en\"><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width\"><title>");
        html.Append(HtmlEncoder.Default.Encode(title)).Append("</title><style>body{font:16px system-ui;background:#fff8ef;color:#29221e}main{max-width:920px;margin:36px auto;padding:20px}article{background:#fff;border:1px solid #ddd1c4;border-radius:12px;margin-block:12px;padding:12px 20px}pre{white-space:pre-wrap;overflow-wrap:anywhere}</style><main><h1>");
        html.Append(HtmlEncoder.Default.Encode(title)).Append("</h1>");
        foreach (var row in rows.Take(limit))
            html.Append("<article><pre>").Append(HtmlEncoder.Default.Encode(JsonSerializer.Serialize(row, PrettyJson))).Append("</pre></article>");
        return html.Append("</main></html>").ToString();
    }

    private static JsonSerializerOptions JsonSerializerOptionsFactory()
    {
        var resolver = new DefaultJsonTypeInfoResolver();
        resolver.Modifiers.Add(type =>
        {
            for (var i = type.Properties.Count - 1; i >= 0; i--)
                if (type.Properties[i].AttributeProvider is MemberInfo member && member.IsDefined(typeof(ForgeIgnoreAttribute), inherit: true))
                {
                    // Keep constructor parameter metadata while excluding the property from writing.
                    type.Properties[i].ShouldSerialize = static (_, _) => false;
                }
        });
        var settings = new JsonSerializerOptions
        {
            IncludeFields = true,
            MaxDepth = 64,
            TypeInfoResolver = resolver,
            Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
        };
        settings.Converters.Add(new FixtureBigIntegerConverter());
        settings.Converters.Add(new FixtureRuneConverter());
        settings.Converters.Add(new FixtureIntPtrConverter());
        settings.Converters.Add(new FixtureUIntPtrConverter());
        settings.MakeReadOnly();
        return settings;
    }

    private static IEnumerable<T> Bounded<T>(IEnumerable<T> rows, int maximum, CancellationToken token)
    {
        using var iterator = rows.GetEnumerator();
        for (var i = 0; ; i++)
        {
            token.ThrowIfCancellationRequested();
            if (!iterator.MoveNext()) yield break;
            if (i >= maximum) throw ObjectSession.Error("FORGE_EXPORT_LIMIT", "$", "The export exceeds the row limit.");
            yield return iterator.Current;
        }
    }
    private static ForgeFormat FromExtension(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".json" => ForgeFormat.Json,
        ".jsonl" or ".ndjson" => ForgeFormat.JsonLines,
        ".csv" => ForgeFormat.Csv,
        ".xml" => ForgeFormat.Xml,
        ".sql" => ForgeFormat.Sql,
        _ => throw new ArgumentException("Choose an explicit supported export format.", nameof(path))
    };
    private static JsonElement Find(JsonElement row, string name, int columns) => row.ValueKind == JsonValueKind.Object ?
        row.TryGetProperty(name, out var cell) ? cell : default : columns == 1 ? row : default;
    private static string Text(JsonElement cell) => cell.ValueKind switch
    {
        JsonValueKind.Null or JsonValueKind.Undefined => "",
        JsonValueKind.String => cell.GetString()!,
        _ => cell.GetRawText()
    };
    private static string Csv(string value, ForgeExportOptions options, bool text)
    {
        var trimmed = value.AsSpan().TrimStart();
        if (text && options.ProtectCsvFormulas && (trimmed.Length > 0 && trimmed[0] is '=' or '+' or '-' or '@' or '＝' or '＋' or '－' or '＠' ||
            value.Length > 0 && value[0] is '\t' or '\r' or '\n'))
            value = "'" + value;
        return value.IndexOfAny([options.Delimiter, '"', '\r', '\n']) >= 0 ? '"' + value.Replace("\"", "\"\"") + '"' : value;
    }
    private static void WriteXml(XmlWriter writer, JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var field in element.EnumerateObject())
                {
                    writer.WriteStartElement("field");
                    writer.WriteAttributeString("name", field.Name);
                    WriteXml(writer, field.Value);
                    writer.WriteEndElement();
                }
                break;
            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray())
                {
                    writer.WriteStartElement("item");
                    WriteXml(writer, item);
                    writer.WriteEndElement();
                }
                break;
            case JsonValueKind.Null:
                writer.WriteAttributeString("null", "true");
                break;
            default:
                writer.WriteString(Text(element));
                break;
        }
    }
    private static string Identifier(string name, ForgeSqlDialect dialect)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (name.Length > 128 || name.Any(char.IsControl)) throw new ArgumentException("SQL identifiers must be bounded and contain no control characters.", nameof(name));
        return dialect switch
        {
            ForgeSqlDialect.SqlServer => "[" + name.Replace("]", "]]") + "]",
            ForgeSqlDialect.MySql => "`" + name.Replace("`", "``") + "`",
            _ => "\"" + name.Replace("\"", "\"\"") + "\""
        };
    }
    private static string Sql(JsonElement cell, ForgeSqlDialect dialect)
    {
        if (cell.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined) return "NULL";
        if (cell.ValueKind == JsonValueKind.Number) return cell.GetRawText();
        if (cell.ValueKind == JsonValueKind.True) return dialect == ForgeSqlDialect.PostgreSql ? "TRUE" : "1";
        if (cell.ValueKind == JsonValueKind.False) return dialect == ForgeSqlDialect.PostgreSql ? "FALSE" : "0";
        var text = Text(cell);
        if (dialect == ForgeSqlDialect.SqlServer)
            return "CONVERT(nvarchar(max),0x" + Convert.ToHexString(Encoding.Unicode.GetBytes(text)) + ")";
        var hex = Convert.ToHexString(Utf8.GetBytes(text));
        if (dialect == ForgeSqlDialect.PostgreSql)
        {
            if (text.Contains('\0')) throw new ArgumentException("PostgreSQL text cannot represent NUL.", nameof(cell));
            return "convert_from(decode('" + hex + "','hex'),'UTF8')";
        }
        return dialect == ForgeSqlDialect.MySql ? "CONVERT(X'" + hex + "' USING utf8mb4)" : "CAST(X'" + hex + "' AS TEXT)";
    }
}
