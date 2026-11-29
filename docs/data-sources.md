# Locale data sources and coverage

[Українська](uk/data-sources.md) · [README](../README.md)

`src/Sunmeat.Forge/Data/locales.json` is an original MIT-licensed vocabulary created for version 1.0.0 on 29 November 2026. The input consists of manually selected common names and public reference facts plus original fictional street labels, product vocabulary and sentences. There is no imported name list, address directory or real profile. The build embeds the UTF-8 JSON and includes the same bytes under `data/` in the NuGet package. [MIT license](../LICENSE) · [Attribution](../THIRD-PARTY-NOTICES.md)

| Locale | Given names | Family names | Places | Sentences | Currency |
| --- | ---: | ---: | ---: | ---: | --- |
| `de-DE` | 10 | 8 | 3 | 3 | `EUR` |
| `en-GB` | 10 | 8 | 3 | 3 | `GBP` |
| `en-US` | 12 | 10 | 3 | 3 | `USD` |
| `es-ES` | 10 | 8 | 3 | 3 | `EUR` |
| `fr-FR` | 10 | 8 | 3 | 3 | `EUR` |
| `it-IT` | 10 | 8 | 3 | 3 | `EUR` |
| `ja-JP` | 10 | 8 | 3 | 3 | `JPY` |
| `pl-PL` | 10 | 8 | 3 | 3 | `PLN` |
| `pt-BR` | 10 | 8 | 3 | 3 | `BRL` |
| `uk-UA` | 27 | 20 | 8 | 4 | `UAH` |

Each place combines a city, region and example postal code. Street lines are fictional and do not assert deliverability. The catalogs are small curated fixtures. They do not represent demographics, validate addresses, inflect personal names, or guarantee a name will not coincide with a real person's. The Japanese locale puts the family name first. Locale selection uses an exact tag match ignoring case, with `en-US` as the default when omitted. Unknown tags fail explicitly. Phone treatment is documented separately. [Contact data](internet.md)
