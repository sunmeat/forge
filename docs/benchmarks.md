# BenchmarkDotNet measurements

[Українська](uk/benchmarks.md) · [README](../README.md)

Run the [manual Benchmarks workflow](https://github.com/sunmeat/forge/actions/workflows/benchmarks.yml) to record warm and cold measurements. Fixtures cover equivalent given-name or scalar output, object materialization, correlated profiles, related tables and streaming to a byte sink. The report records runtime and runner resources.

## Extended benchmark suite and coverage

The suite also measures masks, compiled Fluent regex, verified negative fixtures, the store scenario, materialized and streamed time series, dataset analysis and HTML rendering. Each benchmark records elapsed time and allocation; memory allocation is not peak resident memory. Streaming consumes every point. The report rendering benchmark uses precomputed statistics; analysis is measured separately.

Benchmark runs are manual or triggered by changes to benchmark sources or the benchmark workflow. Results belong to the exact commit, runtime and runner. The short job is suitable for regression exploration, not a universal performance ranking. Do not compare different shapes, seed policies or hosts without qualification. For sustained measurements run a longer BenchmarkDotNet job locally.

CI collects separate Cobertura reports for each of .NET 8–11 on Linux, Windows and macOS. Only the Sunmeat.Forge assembly is included. On Linux, scripts/check-coverage.py checks that all four reports exist and have valid counters, then prints line and branch coverage for each report and the lowest line rate to the job summary. The project target is 90% line coverage. The repository variable FORGE_MIN_LINE_COVERAGE sets a strict minimum; its default is now 90, with structural report checks also required. The release workflow independently requires 90%. Raw coverage artifacts remain available on all three operating systems.

## Verified baseline

Commit `5d9c8fb5a4b67438c5adce9e55c1cad7d18251ba`: [CI](https://github.com/sunmeat/forge/actions/runs/46318593197), [BenchmarkDotNet](https://github.com/sunmeat/forge/actions/runs/46318593242). Lowest Linux line coverage: 95.92%; branch coverage: 84.30%. 110 tests per Linux target. Short-run measurements on a particular runner, not universal guarantees.

| Benchmark | Mean |
| --- | ---: |
| ForgeGivenName | 11.06 ns |
| BogusGivenName | 50.34 ns |
| FakerGivenName | 27,522.61 ns |
| ForgeAuto | 520.531 ns |
| ForgeConfigured | 463.121 ns |
| AutoFixtureBasic | 5,220.228 ns |
| StreamJsonLines (1,000,000 integers, Stream.Null) | 115.806 ms |
