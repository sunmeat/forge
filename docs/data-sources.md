# Locale data sources and coverage

[Українська](uk/data-sources.md) · [README](../README.md)

`src/Sunmeat.Forge/Data/locales.json` is an original MIT-licensed fixture vocabulary, created and expanded for version 1.0.0 on 29 November 2026 (catalog revision 4). Names were manually selected from common naming conventions; geographical entries use ordinary public reference facts and representative postal-code examples. Street labels, company vocabulary, product descriptions and sentences were authored for Forge. No external corpus, scraped name list, real profile or proprietary dataset was imported. The UTF-8 JSON is embedded and the same bytes are shipped under `data/` in the NuGet package. [MIT license](../LICENSE) · [Attribution](../THIRD-PARTY-NOTICES.md)

| Locale | Given names | Family names | Places | Streets | Company words | Products | Jobs | Sentences | Currency |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| `de-DE` | 267 | 283 | 33 | 126 | 57 | 82 | 80 | 511 | `EUR` |
| `en-GB` | 259 | 320 | 32 | 126 | 57 | 85 | 81 | 511 | `GBP` |
| `en-US` | 296 | 321 | 33 | 127 | 57 | 84 | 82 | 511 | `USD` |
| `es-ES` | 248 | 322 | 33 | 126 | 59 | 81 | 75 | 511 | `EUR` |
| `fr-FR` | 254 | 246 | 33 | 126 | 58 | 83 | 77 | 511 | `EUR` |
| `it-IT` | 275 | 259 | 33 | 126 | 58 | 82 | 74 | 511 | `EUR` |
| `ja-JP` | 335 | 343 | 33 | 127 | 62 | 83 | 77 | 511 | `JPY` |
| `pl-PL` | 249 | 285 | 33 | 127 | 56 | 82 | 73 | 511 | `PLN` |
| `pt-BR` | 290 | 219 | 33 | 126 | 58 | 82 | 73 | 511 | `BRL` |
| `uk-UA` | 317 | 388 | 70 | 140 | 73 | 107 | 105 | 524 | `UAH` |

There are 2,790 given-name entries, 2,986 family-name entries and 366 locality entries across the ten locales. Counts are per-locale entries, not globally distinct names. Each place pairs a city or district with its region and a representative postal-code example; codes have not been individually validated against a postal directory. Fictional street lines are not deliverable addresses. Name selection does not model demographic frequencies, gender agreement or surname inflection, and names can coincide with those of real people. Japanese names use family-name-first order. Unknown locale tags fail explicitly; the default is `en-US` and tags match case-insensitively. [Contact data](internet.md)

Catalog expansion can change generated names and places for the same seed compared with earlier development snapshots. Reproducibility requires identical catalog content and package version. The eight catalog categories now contain 14,785 entries in total. These curated vocabularies remain limited; larger verified open datasets can be added later.

Revision 4 adds curated names, surnames, jobs, products and company words, plus combinations of fictional street labels and localized time prefixes and sentence clauses. Combined phrases are synthetic rather than independently authored corpus entries; locality entries are unchanged.
