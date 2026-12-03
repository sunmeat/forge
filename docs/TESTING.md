# Testing

Test projects: Sunmeat.Forge.Tests. Run `dotnet test -c Release` from the solution root. Review [CI](../.github/workflows/ci.yml) for the actual matrix. Regression priorities: seed reproducibility, locales, unique values, related entities and edge cases. Use deterministic fixtures, isolated temporary resources and sanitized data. Record environment, commands and failures; keep performance tests separate in `Sunmeat.Forge.Benchmarks`.
