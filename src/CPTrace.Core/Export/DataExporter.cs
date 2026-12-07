using System.Collections;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;

namespace CPTrace.Core.Export;

public enum ExportFormat
{
    Csv,
    Json,
}

/// <summary>
/// One exported column. <paramref name="Header"/> is the human CSV header ("TVL (USD)"),
/// <paramref name="Key"/> the camelCase JSON property ("tvlUsd"). Numeric values are rounded to
/// <paramref name="Decimals"/> places in both formats so CSV and JSON always agree.
/// </summary>
public sealed record ExportColumn<T>(string Header, string Key, Func<T, object?> Value, int? Decimals = null);

/// <summary>A table to export: what it is, which columns, which rows, and the filters that produced them.</summary>
public sealed class ExportDataset<T>
{
    public required string Dataset { get; init; }

    public required IReadOnlyList<ExportColumn<T>> Columns { get; init; }

    public required IReadOnlyList<T> Rows { get; init; }

    /// <summary>Active UI filters (search text, category…); empty values are omitted from the file.</summary>
    public IReadOnlyDictionary<string, string?> Filters { get; init; } = new Dictionary<string, string?>();

    public string Source { get; init; } = "DefiLlama";

    public DateTimeOffset ExportedAt { get; init; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// CSV/JSON writer shared by every exportable table.
/// CSV: RFC 4180 (CRLF, quoted when needed), UTF-8 with BOM so Excel detects the encoding,
/// invariant-culture numbers without thousands separators, ISO-8601 timestamps.
/// JSON: { "meta": {...}, "data": [...] } with typed values (numbers stay numbers, lists stay arrays).
/// </summary>
public static class DataExporter
{
    public const string Generator = "CPTrace";

    public static string FileFilter(ExportFormat format) => format == ExportFormat.Csv
        ? "CSV spreadsheet (*.csv)|*.csv"
        : "JSON data (*.json)|*.json";

    public static string Extension(ExportFormat format) => format == ExportFormat.Csv ? "csv" : "json";

    /// <summary>e.g. cptrace-chains-2026-12-06-1746.csv</summary>
    public static string SuggestedFileName(string dataset, ExportFormat format, DateTime localNow) =>
        $"cptrace-{dataset}-{localNow:yyyy-MM-dd-HHmm}.{Extension(format)}";

    public static void Export<T>(string path, ExportFormat format, ExportDataset<T> dataset)
    {
        if (format == ExportFormat.Csv)
        {
            ExportCsv(path, dataset);
        }
        else
        {
            ExportJson(path, dataset);
        }
    }

    public static void ExportCsv<T>(string path, ExportDataset<T> dataset)
    {
        using var writer = new StreamWriter(path, append: false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        writer.NewLine = "\r\n";
        writer.WriteLine(string.Join(",", dataset.Columns.Select(c => EscapeCsv(c.Header))));
        foreach (var row in dataset.Rows)
        {
            writer.WriteLine(string.Join(",", dataset.Columns.Select(c => EscapeCsv(FormatCsvValue(c.Value(row), c.Decimals)))));
        }
    }

    public static void ExportJson<T>(string path, ExportDataset<T> dataset)
    {
        using var stream = File.Create(path);
        using var json = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true });

        json.WriteStartObject();

        json.WriteStartObject("meta");
        json.WriteString("generator", Generator);
        json.WriteString("source", dataset.Source);
        json.WriteString("dataset", dataset.Dataset);
        json.WriteString("exportedAt", dataset.ExportedAt.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture));
        json.WriteNumber("rowCount", dataset.Rows.Count);
        json.WriteStartObject("filters");
        foreach (var (key, value) in dataset.Filters.Where(f => !string.IsNullOrWhiteSpace(f.Value)))
        {
            json.WriteString(key, value);
        }

        json.WriteEndObject();
        json.WriteStartArray("columns");
        foreach (var column in dataset.Columns)
        {
            json.WriteStartObject();
            json.WriteString("key", column.Key);
            json.WriteString("header", column.Header);
            json.WriteEndObject();
        }

        json.WriteEndArray();
        json.WriteEndObject();

        json.WriteStartArray("data");
        foreach (var row in dataset.Rows)
        {
            json.WriteStartObject();
            foreach (var column in dataset.Columns)
            {
                json.WritePropertyName(column.Key);
                WriteJsonValue(json, column.Value(row), column.Decimals);
            }

            json.WriteEndObject();
        }

        json.WriteEndArray();
        json.WriteEndObject();
    }

    private static void WriteJsonValue(Utf8JsonWriter json, object? value, int? decimals)
    {
        switch (value)
        {
            case null:
                json.WriteNullValue();
                break;
            case bool b:
                json.WriteBooleanValue(b);
                break;
            case double d when double.IsNaN(d) || double.IsInfinity(d):
                json.WriteNullValue();
                break;
            case double d:
                json.WriteNumberValue(decimals is int places ? Math.Round(d, places) : d);
                break;
            case int i:
                json.WriteNumberValue(i);
                break;
            case long l:
                json.WriteNumberValue(l);
                break;
            case DateTimeOffset dto:
                json.WriteStringValue(dto.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture));
                break;
            case string s:
                json.WriteStringValue(s);
                break;
            case IEnumerable items:
                json.WriteStartArray();
                foreach (var item in items)
                {
                    json.WriteStringValue(item?.ToString());
                }

                json.WriteEndArray();
                break;
            default:
                json.WriteStringValue(value.ToString());
                break;
        }
    }

    private static string FormatCsvValue(object? value, int? decimals) => value switch
    {
        null => string.Empty,
        bool b => b ? "true" : "false",
        double d when double.IsNaN(d) || double.IsInfinity(d) => string.Empty,
        // Fixed-point ("F"), never exponent notation, so 1.2E+11 can't sneak into a spreadsheet.
        double d => decimals is int places
            ? Math.Round(d, places).ToString("F" + places, CultureInfo.InvariantCulture)
            : d.ToString("0.############", CultureInfo.InvariantCulture),
        DateTimeOffset dto => dto.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture),
        string s => s,
        IEnumerable items => string.Join("; ", items.Cast<object?>().Select(i => i?.ToString())),
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? string.Empty,
    };

    private static string EscapeCsv(string value) =>
        value.IndexOfAny([',', '"', '\n', '\r']) >= 0
            ? "\"" + value.Replace("\"", "\"\"") + "\""
            : value;
}
