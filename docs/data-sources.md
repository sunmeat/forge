# Locale data sources and coverage

[Українська](uk/data-sources.md) · [README](../README.md)

`src/Sunmeat.Forge/Data/locales.json` is an original MIT-licensed fixture vocabulary, created and expanded for version 1.0.0 on 29 November 2026 (catalog revision 3). Names were manually selected from common naming conventions; geographical entries use ordinary public reference facts and representative postal-code examples. Street labels, company vocabulary, product descriptions and sentences were authored for Forge. No external corpus, scraped name list, real profile or proprietary dataset was imported. The UTF-8 JSON is embedded and the same bytes are shipped under `data/` in the NuGet package. [MIT license](../LICENSE) · [Attribution](../THIRD-PARTY-NOTICES.md)

| Locale | Given names | Family names | Places | Streets | Company words | Products | Jobs | Sentences | Currency |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| `de-DE` | 176 | 193 | 33 | 31 | 34 | 45 | 45 | 31 | `EUR` |
| `en-GB` | 173 | 230 | 32 | 31 | 34 | 46 | 45 | 31 | `GBP` |
| `en-US` | 189 | 217 | 33 | 31 | 34 | 46 | 45 | 31 | `USD` |
| `es-ES` | 169 | 162 | 33 | 31 | 34 | 45 | 45 | 31 | `EUR` |
| `fr-FR` | 177 | 171 | 33 | 31 | 34 | 45 | 45 | 31 | `EUR` |
| `it-IT` | 177 | 191 | 33 | 31 | 34 | 45 | 45 | 31 | `EUR` |
| `ja-JP` | 217 | 217 | 33 | 31 | 34 | 45 | 45 | 31 | `JPY` |
| `pl-PL` | 182 | 203 | 33 | 31 | 32 | 45 | 45 | 31 | `PLN` |
| `pt-BR` | 183 | 184 | 33 | 31 | 34 | 45 | 45 | 31 | `BRL` |
| `uk-UA` | 248 | 284 | 70 | 44 | 46 | 66 | 65 | 44 | `UAH` |

There are 1,891 given-name entries, 2,052 family-name entries and 366 locality entries across the ten locales. Counts are per-locale entries, not globally distinct names. Each place pairs a city or district with its region and a representative postal-code example; codes have not been individually validated against a postal directory. Fictional street lines are not deliverable addresses. Name selection does not model demographic frequencies, gender agreement or surname inflection, and names can coincide with those of real people. Japanese names use family-name-first order. Unknown locale tags fail explicitly; the default is `en-US` and tags match case-insensitively. [Contact data](internet.md)

Catalog expansion can change generated names and places for the same seed compared with earlier development snapshots. Reproducibility requires identical catalog content and package version. The eight catalog categories now contain 6,248 entries in total. These curated vocabularies remain limited; larger verified open datasets can be added later.
