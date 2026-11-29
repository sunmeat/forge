using BenchmarkDotNet.Attributes;
using Sunmeat.Forge;

[MemoryDiagnoser]
public class AdvancedBenchmarks
{
    private readonly ForgeGenerator forge = Forge.Create(42);
    private ForgeRuleGenerator<BenchmarkCode> configured = null!;
    private ForgeInvalidBuilder<BenchmarkCode> invalid = null!;
    private ForgeDataset dataset = null!;
    private ForgeReport report = null!;
    private readonly ForgeTimeSeriesOptions series = new()
    {
        InitialValue = 100,
        TrendPerStep = .2,
        SeasonalAmplitude = 10,
        NoiseStandardDeviation = 2,
        AnomalyProbability = .03,
        MissingProbability = .02
    };

    [GlobalSetup]
    public void Setup()
    {
        configured = forge.For<BenchmarkCode>()
            .Rule(x => x.Code).Regex("[A-Z]{3}-[0-9]{5}")
            .Build();
        invalid = forge.Invalid<BenchmarkCode>()
            .From(row => new BenchmarkCode(row.Pattern("???-#####")))
            .Violate("EMPTY", nameof(BenchmarkCode.Code), item => item with { Code = "" }, item => item.Code.Length == 0);
        dataset = forge.Scenarios().ECommerce(100, 50, 1000, 3);
        report = ForgeExport.Analyze(dataset);
    }

    [Benchmark] public string Mask() => forge.Pattern("???-#####");
    [Benchmark] public BenchmarkCode ConfiguredRegex() => configured.Generate();
    [Benchmark] public List<ForgeTestCase<BenchmarkCode>> NegativeFixtures() => invalid.Generate(1000, .2);
    [Benchmark] public ForgeDataset StoreScenario() => forge.Scenarios().ECommerce(100, 50, 1000, 3);
    [Benchmark] public List<ForgeTimePoint> MaterializedSeries() => forge.TimeSeries(10_000, series);
    [Benchmark]
    public int StreamingSeries()
    {
        var count = 0;
        foreach (var point in forge.StreamTimeSeries(10_000, series))
            if (point.Value.HasValue) count++;
        return count;
    }
    [Benchmark] public ForgeReport AnalyzeDataset() => ForgeExport.Analyze(dataset);
    [Benchmark] public string RenderReport() => ForgeExport.HtmlReport(report, "Benchmark");
}

public sealed record BenchmarkCode(string Code);
