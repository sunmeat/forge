# Locale data sources and coverage

[Українська](uk/data-sources.md) · [README](../README.md)

The UTF-8 catalogs in `src/Sunmeat.Forge/Data/Locales/` are original MIT-licensed fixture data. Revision 4 expanded the original ten locales on 29 November 2026. Revision 5 added eighteen locales and word, department and industry vocabularies for all twenty-eight on 30 November 2026. Common names and locality tuples were selected manually. Street labels, company vocabulary, product labels and text fixtures were written for Forge. The original ten also contain synthetic phrases built from local prefixes and clauses. No external datasets or personal records were imported. Each JSON file is embedded as a separate resource and included byte-for-byte in `data/locales/` in the NuGet package. [MIT license](../LICENSE) · [Attribution](../THIRD-PARTY-NOTICES.md)

| Locale | Given names | Family names | Places | Streets | Company words | Products | Jobs | Sentences | Words | Departments | Industries | Currency |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| `ar-SA` | 36 | 36 | 18 | 12 | 10 | 16 | 15 | 16 | 18 | 8 | 8 | `SAR` |
| `cs-CZ` | 36 | 36 | 16 | 12 | 10 | 16 | 15 | 16 | 18 | 8 | 8 | `CZK` |
| `de-DE` | 267 | 283 | 33 | 126 | 57 | 82 | 80 | 511 | 24 | 8 | 8 | `EUR` |
| `el-GR` | 36 | 36 | 17 | 12 | 10 | 16 | 15 | 16 | 18 | 8 | 8 | `EUR` |
| `en-AU` | 36 | 36 | 21 | 12 | 10 | 12 | 12 | 12 | 18 | 8 | 8 | `AUD` |
| `en-CA` | 40 | 36 | 20 | 12 | 10 | 12 | 12 | 12 | 18 | 8 | 8 | `CAD` |
| `en-GB` | 259 | 320 | 32 | 126 | 57 | 85 | 81 | 511 | 24 | 8 | 8 | `GBP` |
| `en-US` | 296 | 321 | 33 | 127 | 57 | 84 | 82 | 511 | 24 | 8 | 8 | `USD` |
| `es-ES` | 248 | 322 | 33 | 126 | 59 | 81 | 75 | 511 | 24 | 8 | 8 | `EUR` |
| `es-MX` | 36 | 36 | 22 | 12 | 10 | 12 | 12 | 12 | 18 | 8 | 8 | `MXN` |
| `fi-FI` | 36 | 36 | 20 | 12 | 10 | 16 | 15 | 16 | 18 | 8 | 8 | `EUR` |
| `fr-FR` | 254 | 246 | 33 | 126 | 58 | 83 | 77 | 511 | 24 | 8 | 8 | `EUR` |
| `he-IL` | 36 | 36 | 17 | 12 | 10 | 16 | 15 | 16 | 18 | 8 | 8 | `ILS` |
| `hi-IN` | 36 | 36 | 22 | 12 | 10 | 16 | 15 | 16 | 18 | 8 | 8 | `INR` |
| `it-IT` | 275 | 259 | 33 | 126 | 58 | 82 | 74 | 511 | 24 | 8 | 8 | `EUR` |
| `ja-JP` | 335 | 343 | 33 | 127 | 62 | 83 | 77 | 511 | 24 | 8 | 8 | `JPY` |
| `ko-KR` | 36 | 36 | 19 | 12 | 10 | 16 | 15 | 16 | 18 | 8 | 8 | `KRW` |
| `nl-NL` | 36 | 36 | 16 | 12 | 10 | 16 | 15 | 16 | 18 | 8 | 8 | `EUR` |
| `pl-PL` | 249 | 285 | 33 | 127 | 56 | 82 | 73 | 511 | 24 | 8 | 8 | `PLN` |
| `pt-BR` | 290 | 219 | 33 | 126 | 58 | 82 | 73 | 511 | 24 | 8 | 8 | `BRL` |
| `pt-PT` | 36 | 36 | 23 | 12 | 10 | 12 | 12 | 12 | 18 | 8 | 8 | `EUR` |
| `ro-RO` | 36 | 36 | 16 | 12 | 10 | 16 | 15 | 16 | 18 | 8 | 8 | `RON` |
| `sk-SK` | 36 | 36 | 16 | 12 | 10 | 16 | 15 | 16 | 18 | 8 | 8 | `EUR` |
| `sv-SE` | 36 | 36 | 21 | 12 | 10 | 16 | 15 | 16 | 18 | 8 | 8 | `SEK` |
| `tr-TR` | 36 | 36 | 18 | 12 | 10 | 16 | 15 | 16 | 18 | 8 | 8 | `TRY` |
| `uk-UA` | 317 | 388 | 70 | 140 | 73 | 107 | 105 | 524 | 36 | 12 | 12 | `UAH` |
| `zh-CN` | 38 | 36 | 18 | 12 | 10 | 16 | 15 | 16 | 18 | 8 | 8 | `CNY` |
| `zh-TW` | 36 | 36 | 23 | 12 | 10 | 16 | 15 | 16 | 18 | 8 | 8 | `TWD` |

The catalog contains 18,660 entries, including 3,444 given names, 3,634 family names and 709 localities. Counts describe entries per locale. Common names can appear in multiple catalogs. The original ten locales have deeper vocabularies. Each of the additional eighteen contains at least 36 given names, 36 family names and 16 localities.

Each locality pairs a city or district with its region and an example postal code. The Taiwan catalog uses three-digit postal zones. Postal codes are representative examples and have not been checked individually for deliverability. Street lines are fictional. Names can coincide with those of real people, and sampling does not model demographic frequency, gender agreement, or surname inflection. Industry labels are human-readable fixture vocabulary. [Address formats](address.md) · [Contact fixtures](internet.md)

Revision 5 preserves the order and contents of the eight original vocabulary categories. Existing operations that use those categories retain their sampling order. The new country-code and business conventions change automatic output for newly recognized members, and the HR scenario now samples department labels. [Reproducibility](deterministic-generation.md)
