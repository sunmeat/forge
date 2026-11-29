# Locale selection

[Українська](uk/localization.md) · [README](../README.md)

Pass a bundled BCP 47 tag to `Forge.Create` or `ForgeOptions.Locale`. A generator uses one locale across its operation. For mixed-locale datasets create one generator per locale and combine rows explicitly. Locale selection is independent of .NET ambient culture. Japanese names use family-name-first order. [Catalog coverage](data-sources.md)
