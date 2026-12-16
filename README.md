![Sunmeat.Forge logo](https://raw.githubusercontent.com/sunmeat/forge/main/docs/forge.png)

# Sunmeat.Forge

**Forge your data. Fuel your ideas.**

**Realistic data. Zero repetitive code.**

Forge generates localized synthetic profiles, populates public .NET models, and creates related fixtures with reproducible seeds.

[![NuGet](https://img.shields.io/nuget/v/Sunmeat.Forge?label=NuGet)](https://www.nuget.org/packages/Sunmeat.Forge)
[![CI](https://github.com/sunmeat/forge/actions/workflows/ci.yml/badge.svg)](https://github.com/sunmeat/forge/actions/workflows/ci.yml)
[![MIT](https://img.shields.io/badge/license-MIT-blue)](https://github.com/sunmeat/forge/blob/main/LICENSE)
[![.NET](https://img.shields.io/badge/.NET-8%20%7C%209%20%7C%2010%20%7C%2011-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![Support development](https://img.shields.io/badge/Support_development-EA4AAA?logo=githubsponsors&logoColor=white)](https://sunmeat.dev/support)

[Українська](https://github.com/sunmeat/forge/blob/main/README.uk.md)

## Install

Current release: **1.0.0**. Install from NuGet or build and install locally. [Packaging and publishing](https://github.com/sunmeat/forge/blob/main/docs/publishing.md)

Install this version using the .NET CLI:

```shell
dotnet add package Sunmeat.Forge --version 1.0.0
```

Forge targets .NET 8, 9, 10 and 11. [Compatibility](https://github.com/sunmeat/forge/blob/main/docs/compatibility.md)

## Quick start

### Generate a fixture in one line

```csharp
using Sunmeat.Forge;

var row = Forge.Generate<Customer>();
Console.WriteLine(row.Email);

record Customer(int Id, string FullName, string Email, DateOnly BirthDate, int Age);
```

### Generate individual values

```csharp
using Sunmeat.Forge;

Console.WriteLine(Forge.FirstName("uk-UA"));
Console.WriteLine(Forge.LastName("fr-FR"));
Console.WriteLine(Forge.CurrencyCode("ja-JP"));
Console.WriteLine(Forge.FormatDate(new DateOnly(2025, 4, 23), "fi-FI"));
Console.WriteLine(Forge.Paragraph("zh-TW"));
Console.WriteLine(Forge.Guid());

var forge = Forge.Create(seed: 42, locale: "uk-UA");
Console.WriteLine(forge.City());
Console.WriteLine(forge.BirthDate());
Console.WriteLine(forge.Int(1, 100));
```

Each standalone call creates a separate sample. Use `forge.Person()` or `forge.Sample` when multiple values must belong to the same profile.

### Fix the locale, seed and reference date

```csharp
using Sunmeat.Forge;

var forge = Forge.Create(new ForgeOptions
{
    Locale = "uk-UA",
    Seed = 42,
    ReferenceDate = new DateOnly(2025, 1, 1)
});
var profiles = forge.Generate<ForgePerson>(3);
Console.WriteLine(profiles[0].Address.City);
```

### Register a custom generator

```csharp
using Sunmeat.Forge;

var forge = Forge.Create(42)
    .RegisterFactory<Money>(row => new Money(row.Decimal(10, 1000), "EUR"))
    .RegisterSemantic("Nickname", row => row.FirstName());
var money = forge.Generate<Money>();
Console.WriteLine(money.Currency);

record Money(decimal Amount, string Currency);
```

Registrations belong to an independent generator and apply to automatic model generation.

### Compute dependent values

```csharp
using Sunmeat.Forge;

var sales = Forge.Create(42).For<Sale>()
    .Rule(x => x.Quantity).Between(1, 10)
    .Rule(x => x.UnitPrice).Between(10m, 50m)
    .Rule(x => x.Total).Use(row => row.Get<int>(nameof(Sale.Quantity)) * row.Get<decimal>(nameof(Sale.UnitPrice)),
        x => x.Quantity, x => x.UnitPrice)
    .Generate(10);
Console.WriteLine(sales.Count);

record Sale(int Quantity, decimal UnitPrice, decimal Total);
```

### Generate related tables and export rows

```csharp
using Sunmeat.Forge;

var dataset = Forge.Create(42).Dataset()
    .Entity<Customer>(5)
    .Entity<Order>(20)
    .OneToMany((Customer customer) => customer.Id, (Order order) => order.CustomerId)
    .Build();
using var stream = new MemoryStream();
ForgeExport.Write(dataset.Table<Order>(), stream, ForgeFormat.JsonLines);
Console.WriteLine(stream.Length);

record Customer(int Id, string Name);
record Order(int Id, int CustomerId, decimal Price);
```

### Generate a ready-made scenario and report

```csharp
using Sunmeat.Forge;

var forge = Forge.Create(42, "uk-UA");
var dataset = forge.Scenarios().ECommerce();
Console.WriteLine(forge.Pattern("ORD-####-??"));
Console.WriteLine(forge.Regex("[A-Z]{3}[0-9]{5}"));
Console.WriteLine(forge.TimeSeries(30).Count);
Console.WriteLine(Forge.EdgeCases<int>().Count);
File.WriteAllText("report.html", ForgeExport.HtmlReport(dataset, "Forge report"));
```

12 built-in scenarios provide 44 related models. The 28 bundled locales contain 18,660 catalog entries. Forge also supports labeled invalid fixtures, typed boundary cases, masks, a bounded regular-expression subset, time series and offline data profiling.

[Scenarios](https://github.com/sunmeat/forge/blob/main/docs/scenarios.md) · [Invalid data](https://github.com/sunmeat/forge/blob/main/docs/invalid-data.md) · [Time series](https://github.com/sunmeat/forge/blob/main/docs/time-series.md) · [HTML reports](https://github.com/sunmeat/forge/blob/main/docs/html-reports.md)

## Built-in generators

Generate names, correlated profiles, addresses, example-domain emails and URLs, safe phone fixtures, companies, products, job titles, departments, industries, localized words and paragraphs, dates, currency codes, numbers, GUIDs, and statistical distributions. The core also generates public model graphs, collections, and records.

Use `Forge.Locales` to discover the bundled tags. Every locale works offline and loads its own catalog when selected. [Locale coverage](https://github.com/sunmeat/forge/blob/main/docs/data-sources.md)

## Documentation and examples

[Quick start](https://github.com/sunmeat/forge/blob/main/docs/getting-started.md) · [Generator catalog](https://github.com/sunmeat/forge/blob/main/docs/generator-catalog.md) · [Locale data](https://github.com/sunmeat/forge/blob/main/docs/data-sources.md) · [Related datasets](https://github.com/sunmeat/forge/blob/main/docs/related-entities.md) · [Export](https://github.com/sunmeat/forge/blob/main/docs/export.md) · [Screenshots](https://github.com/sunmeat/forge/blob/main/docs/html-reports.md) · [Benchmarks](https://github.com/sunmeat/forge/blob/main/docs/benchmarks.md)

## Sunmeat ecosystem

Independent .NET libraries with a shared philosophy: simple APIs, modularity and open source.

| Library | Purpose | NuGet / Status |
| --- | --- | --- |
| [Sunmeat.Prism](https://github.com/sunmeat/prism) | Serialization and format conversion | [NuGet](https://www.nuget.org/packages/Sunmeat.Prism) |
| [Sunmeat.Pulse](https://github.com/sunmeat/pulse) | Structured logging | [NuGet](https://www.nuget.org/packages/Sunmeat.Pulse) |
| [Sunmeat.Nexus](https://github.com/sunmeat/nexus) | HTTP requests and API communication | [NuGet](https://www.nuget.org/packages/Sunmeat.Nexus) |
| [Sunmeat.Lens](https://github.com/sunmeat/lens) | Code analysis and architecture visualization | [NuGet](https://www.nuget.org/packages/Sunmeat.Lens) · [Roslyn](https://www.nuget.org/packages/Sunmeat.Lens.Roslyn) · [Raster](https://www.nuget.org/packages/Sunmeat.Lens.Raster) |
| [Sunmeat.Guard](https://github.com/sunmeat/guard) | Validation and argument checks | [NuGet](https://www.nuget.org/packages/Sunmeat.Guard) |
| [Sunmeat.Diff](https://github.com/sunmeat/diff) | Data comparison and patches | [NuGet](https://www.nuget.org/packages/Sunmeat.Diff) |
| [Sunmeat.Morph](https://github.com/sunmeat/morph) | Object mapping and transformation | [NuGet](https://www.nuget.org/packages/Sunmeat.Morph) |
| [Sunmeat.Forge](https://github.com/sunmeat/forge) **(this project)** | Synthetic data and test fixtures | [NuGet](https://www.nuget.org/packages/Sunmeat.Forge) |
| [Sunmeat.Signal](https://github.com/sunmeat/signal) | Multichannel notifications | [NuGet](https://www.nuget.org/packages/Sunmeat.Signal) · [Extensions.DependencyInjection](https://www.nuget.org/packages/Sunmeat.Signal.Extensions.DependencyInjection) |
| [Sunmeat.Vault](https://github.com/sunmeat/vault) | Cryptography and secret storage | [NuGet](https://www.nuget.org/packages/Sunmeat.Vault) |
| [Sunmeat.Portal](https://github.com/sunmeat/portal) | File systems, storage and backups | [NuGet](https://www.nuget.org/packages/Sunmeat.Portal/) |
| [Sunmeat.Scribe](https://github.com/sunmeat/scribe) | Document generation and processing | [NuGet 1.0.0](https://www.nuget.org/packages/Sunmeat.Scribe/1.0.0) |
| [Sunmeat.Flux](https://github.com/sunmeat/flux) | In-process Mediator, CQRS and Event Bus | [NuGet 1.0.0](https://www.nuget.org/packages/Sunmeat.Flux/) |
| [Sunmeat.Synapse](https://github.com/sunmeat/synapse) | Unified API for cloud and local AI models, routing and cost control | [NuGet 1.0.0](https://www.nuget.org/packages/Sunmeat.Synapse/) |

[All published packages](https://www.nuget.org/profiles/sunmeat) · [Ecosystem website](https://sunmeat.dev/dotnet)


---

## ❤️ Support the project

Sunmeat.Forge is free, open-source software created and
maintained by an independent developer.

If Forge saves you time, makes testing easier, or helps
you build better applications, consider supporting its
continued development.

Building free developer tools takes time, effort,
curiosity, and resources.

Your support helps fund:

- New generators and realistic synthetic datasets.
- More languages and international localization.
- Performance improvements and optimizations.
- Documentation, examples, and automated tests.
- Long-term maintenance and platform compatibility.
- Development tools, infrastructure, and AI-assisted
  development subscriptions, including ChatGPT.
- New open-source .NET libraries for the community.

Every contribution, regardless of its size, makes a difference.

Even a small donation can help turn the next idea
into another free tool for developers.

If this library saved you an hour, consider helping
the developer create the next one.

[![Support development](https://img.shields.io/badge/Support_development-EA4AAA?style=for-the-badge&logo=githubsponsors&logoColor=white)](https://sunmeat.dev/support)
[![Patreon](https://img.shields.io/badge/Patreon-000000?style=for-the-badge&logo=patreon&logoColor=white)](https://www.patreon.com/sunmeat)
[![Monobank](https://img.shields.io/badge/Monobank-181717?style=for-the-badge&logoColor=white)](https://send.monobank.ua/2YRyvEGWAn)
[![Star on GitHub](https://img.shields.io/badge/Star_on_GitHub-181717?style=for-the-badge&logo=github&logoColor=white)](https://github.com/sunmeat/forge)
[![Developer website](https://img.shields.io/badge/sunmeat.dev-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://sunmeat.dev/)


Financial support is entirely optional.
All library features remain free and open source.

You can also support the project by starring the repository,
reporting issues, contributing code, or sharing Forge with
other developers.


---

**Built with curiosity. Shared with the community.**

Copyright © 2026 Oleksandr Zahoruiko · [sunmeat.dev](https://sunmeat.dev/)
