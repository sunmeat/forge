# BenchmarkDotNet measurements

[Українська](uk/benchmarks.md) · [README](../README.md)

Run the [manual Benchmarks workflow](https://github.com/sunmeat/forge/actions/workflows/benchmarks.yml) to record warm and cold measurements. Fixtures cover equivalent given-name or scalar output, object materialization, correlated profiles, related tables and streaming to a byte sink. The report records runtime and runner resources.

## Extended benchmark suite and coverage

The suite also measures masks, compiled Fluent regex, verified negative fixtures, the store scenario, materialized and streamed time series, dataset analysis and HTML rendering. Each benchmark records elapsed time and allocation; memory allocation is not peak resident memory. Streaming consumes every point. The report rendering benchmark uses precomputed statistics; analysis is measured separately.

Benchmark runs are manual or triggered by changes to benchmark sources or the benchmark workflow. Results belong to the exact commit, runtime and runner. The short job is suitable for regression exploration, not a universal performance ranking. Do not compare different shapes, seed policies or hosts without qualification. For sustained measurements run a longer BenchmarkDotNet job locally.

CI collects separate Cobertura reports for each of .NET 8–11 on Linux, Windows and macOS. Only the Sunmeat.Forge assembly is included. On Linux, scripts/check-coverage.py checks that all four reports exist and have valid counters, then prints line and branch coverage for each report and the lowest line rate to the job summary. The project target is 90% line coverage. The repository variable FORGE_MIN_LINE_COVERAGE sets a strict minimum; until a measured baseline is reviewed, its default is 0 (report-only for the rate, structural report checks still fail CI). No measured coverage percentage is asserted here. Raw coverage artifacts remain available on all three operating systems.
