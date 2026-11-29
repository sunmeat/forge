# Locale data sources and coverage

[Українська](uk/data-sources.md) · [README](../README.md)

`src/Sunmeat.Forge/Data/locales.json` is an original MIT-licensed fixture vocabulary, created and expanded for version 1.0.0 on 29 November 2026 (catalog revision 2). Names were manually selected from common naming conventions; geographical entries use ordinary public reference facts and representative postal-code examples. Street labels, company vocabulary, product descriptions and sentences were authored for Forge. No external corpus, scraped name list, real profile or proprietary dataset was imported. The UTF-8 JSON is embedded and the same bytes are shipped under `data/` in the NuGet package. [MIT license](../LICENSE) · [Attribution](../THIRD-PARTY-NOTICES.md)

| Locale | Given names | Family names | Places | Streets | Company words | Products | Jobs | Sentences | Currency |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| `de-DE` | 65 | 68 | 15 | 15 | 16 | 21 | 21 | 15 | `EUR` |
| `en-GB` | 67 | 79 | 14 | 15 | 16 | 22 | 21 | 15 | `GBP` |
| `en-US` | 76 | 84 | 15 | 15 | 16 | 22 | 21 | 15 | `USD` |
| `es-ES` | 64 | 58 | 15 | 15 | 16 | 21 | 21 | 15 | `EUR` |
| `fr-FR` | 65 | 63 | 15 | 15 | 16 | 21 | 21 | 15 | `EUR` |
| `it-IT` | 62 | 59 | 15 | 15 | 16 | 21 | 21 | 15 | `EUR` |
| `ja-JP` | 66 | 64 | 15 | 15 | 16 | 21 | 21 | 15 | `JPY` |
| `pl-PL` | 67 | 64 | 15 | 15 | 16 | 21 | 21 | 15 | `PLN` |
| `pt-BR` | 63 | 59 | 15 | 15 | 16 | 21 | 21 | 15 | `BRL` |
| `uk-UA` | 108 | 108 | 30 | 20 | 22 | 30 | 29 | 20 | `UAH` |

There are 703 given-name entries, 706 family-name entries and 164 locality entries across the ten locales. Counts are per-locale entries, not globally distinct names. Each place pairs a city or district with its region and a representative postal-code example; codes have not been individually validated against a postal directory. Fictional street lines are not deliverable addresses. Name selection does not model demographic frequencies, gender agreement or surname inflection, and names can coincide with those of real people. Japanese names use family-name-first order. Unknown locale tags fail explicitly; the default is `en-US` and tags match case-insensitively. [Contact data](internet.md)

Catalog expansion can change generated names and places for the same seed compared with earlier development snapshots. Reproducibility requires identical catalog content and package version. These curated vocabularies remain intentionally limited; larger verified open datasets can be added later.
