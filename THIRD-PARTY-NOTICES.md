# Data and dependency notices

The locale vocabulary, address examples and text templates in `data/locales/` were authored and expanded for Sunmeat.Forge (catalog revision 5, 30 November 2026) and are distributed under MIT, copyright 2026 Oleksandr Zahoruiko. Common names, city names, example postal codes, dialing prefixes and ISO currency identifiers are ordinary reference facts. Postal-code examples are illustrative. No third-party datasets or personal records were imported. [Origins and coverage](https://github.com/sunmeat/forge/blob/main/docs/data-sources.md)

The core package has no external package dependencies. The repository uses separately distributed xUnit, Coverlet, BenchmarkDotNet, Bogus, AutoFixture and Faker.Net tooling for tests and measurements. Those tools do not ship in `Sunmeat.Forge.nupkg`.
