# Data and dependency notices

The bundled locale vocabulary, address examples, and text templates in `data/locales.json` were authored and expanded for Sunmeat.Forge (catalog revision 3) and are distributed under MIT, copyright 2026 Oleksandr Zahoruiko. Common names, city names, example postal codes, dialing prefixes and ISO currency identifiers represent ordinary reference facts; postal-code examples are not individually verified for delivery. Forge does not bundle a third-party dataset, a real person record, or a copy of a competitor's corpus. [Origins and coverage](https://github.com/sunmeat/forge/blob/main/docs/data-sources.md)

The core package has no external package dependencies. The repository uses separately distributed xUnit, Coverlet, BenchmarkDotNet, Bogus, AutoFixture and Faker.Net tooling for tests and measurements. Those tools do not ship in `Sunmeat.Forge.nupkg`.
