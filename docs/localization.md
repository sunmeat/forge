# Locale selection

[Українська](uk/localization.md) · [README](../README.md)

Pass one of the BCP 47 tags in `Forge.Locales` to `Forge.Create` or `ForgeOptions.Locale`. Tags match case-insensitively and `Options.Locale` returns the canonical form. The default is `en-US`. Unknown tags raise an argument error. Listing tags reads resource metadata only. Creating a generator loads the selected resource and caches it for reuse.

A generator uses one locale across its operation. For mixed-locale datasets create one generator per locale and combine the rows. Japanese, Korean and Chinese profiles put the family name first. Korean and Chinese profiles join the two name parts without a space. Use `FormatDate` to render dates with the selected locale. [Catalog coverage](data-sources.md) · [Dates](dates.md)
