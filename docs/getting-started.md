# Getting started

[Українська](uk/getting-started.md) · [README](../README.md)

Install from the [local NuGet feed](publishing.md), import `Sunmeat.Forge`, and call `Forge.Generate<Customer>()` for a public fixture model. Use `Forge.Create(42, "uk-UA")` for a controlled locale and seed. The [README](../README.md) contains executable examples for rules and linked tables.

```shell
dotnet run --project samples/Forge.Playground
dotnet run --project samples/Forge.Playground -- --examples reports
```

The interactive sample asks for a locale, seed, and row count. The export command writes example JSON, SQL and an offline HTML report to the supplied directory. [See captured output](html-reports.md)

[Object generation](object-generation.md) · [Rules](fluent-configuration.md) · [Dataset links](related-entities.md) · [Streaming](streaming.md) · [All guides](catalog.md)
