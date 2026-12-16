![Логотип Sunmeat.Forge](https://raw.githubusercontent.com/sunmeat/forge/main/docs/forge.png)

# Sunmeat.Forge

**Forge your data. Fuel your ideas.**

**Realistic data. Zero repetitive code.**

Forge створює локалізовані синтетичні профілі, заповнює публічні моделі .NET і генерує пов’язані тестові дані з відтворюваним seed.

[![NuGet](https://img.shields.io/nuget/v/Sunmeat.Forge?label=NuGet)](https://www.nuget.org/packages/Sunmeat.Forge)
[![CI](https://github.com/sunmeat/forge/actions/workflows/ci.yml/badge.svg)](https://github.com/sunmeat/forge/actions/workflows/ci.yml)
[![MIT](https://img.shields.io/badge/license-MIT-blue)](https://github.com/sunmeat/forge/blob/main/LICENSE)
[![.NET](https://img.shields.io/badge/.NET-8%20%7C%209%20%7C%2010%20%7C%2011-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![Підтримати розробку](https://img.shields.io/badge/Support_development-EA4AAA?logo=githubsponsors&logoColor=white)](https://sunmeat.dev/support)

[English](https://github.com/sunmeat/forge/blob/main/README.md)

## Встановлення

Поточна опублікована версія — **1.0.0**. Пакет доступний на NuGet; також можна зібрати й установити його локально. [Збирання й публікація](https://github.com/sunmeat/forge/blob/main/docs/uk/publishing.md)

Встановіть цю версію через .NET CLI:

```shell
dotnet add package Sunmeat.Forge --version 1.0.0
```

Forge орієнтований на .NET 8, 9, 10 і 11. [Сумісність](https://github.com/sunmeat/forge/blob/main/docs/uk/compatibility.md)

## Швидкий старт

### Згенеруйте об’єкт в один рядок

```csharp
using Sunmeat.Forge;

var row = Forge.Generate<Customer>();
Console.WriteLine(row.Email);

record Customer(int Id, string FullName, string Email, DateOnly BirthDate, int Age);
```

### Генеруйте окремі значення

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

Кожен окремий виклик створює незалежний зразок. Використовуйте `forge.Person()` або `forge.Sample`, якщо кілька значень мають належати одному профілю.

### Задайте локаль, seed і базову дату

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

### Зареєструйте власний генератор

```csharp
using Sunmeat.Forge;

var forge = Forge.Create(42)
    .RegisterFactory<Money>(row => new Money(row.Decimal(10, 1000), "EUR"))
    .RegisterSemantic("Nickname", row => row.FirstName());
var money = forge.Generate<Money>();
Console.WriteLine(money.Currency);

record Money(decimal Amount, string Currency);
```

Реєстрації належать незалежному генератору й застосовуються до автоматичної генерації моделей.

### Обчисліть залежні значення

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

### Згенеруйте пов’язані таблиці й експортуйте рядки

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

### Створіть готовий сценарій і звіт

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

12 вбудованих сценаріїв містять 44 пов’язані моделі. 28 локалей містять 18 660 записів словників. Forge також підтримує позначені некоректні дані, типізовані граничні випадки, маски, обмежену підмножину регулярних виразів, часові ряди та автономне профілювання даних.

[Сценарії](https://github.com/sunmeat/forge/blob/main/docs/uk/scenarios.md) · [Некоректні дані](https://github.com/sunmeat/forge/blob/main/docs/uk/invalid-data.md) · [Часові ряди](https://github.com/sunmeat/forge/blob/main/docs/uk/time-series.md) · [HTML-звіти](https://github.com/sunmeat/forge/blob/main/docs/uk/html-reports.md)

## Вбудовані генератори

Генеруйте імена, узгоджені профілі, адреси, email і URL у тестовому домені, телефонні зразки, компанії, товари, професії, назви відділів і галузей, локалізовані слова й абзаци, дати, коди валют, числа, GUID і статистичні розподіли. Ядро також генерує публічні графи моделей, колекції та записи.

Повний список тегів доступний у `Forge.Locales`. Кожна локаль працює без мережі й завантажує свій словник під час вибору. [Покриття локалей](https://github.com/sunmeat/forge/blob/main/docs/uk/data-sources.md)

## Документація та приклади

[Початок роботи](https://github.com/sunmeat/forge/blob/main/docs/uk/getting-started.md) · [Каталог генераторів](https://github.com/sunmeat/forge/blob/main/docs/uk/generator-catalog.md) · [Дані локалей](https://github.com/sunmeat/forge/blob/main/docs/uk/data-sources.md) · [Пов’язані набори](https://github.com/sunmeat/forge/blob/main/docs/uk/related-entities.md) · [Експорт](https://github.com/sunmeat/forge/blob/main/docs/uk/export.md) · [Знімки екрана](https://github.com/sunmeat/forge/blob/main/docs/uk/html-reports.md) · [Вимірювання](https://github.com/sunmeat/forge/blob/main/docs/uk/benchmarks.md)

## Екосистема Sunmeat

Незалежні бібліотеки .NET зі спільною філософією: простий API, модульність і відкритий код.

| Бібліотека | Призначення | NuGet / Статус |
| --- | --- | --- |
| [Sunmeat.Prism](https://github.com/sunmeat/prism) | Серіалізація та перетворення форматів | [NuGet](https://www.nuget.org/packages/Sunmeat.Prism) |
| [Sunmeat.Pulse](https://github.com/sunmeat/pulse) | Структуроване логування | [NuGet](https://www.nuget.org/packages/Sunmeat.Pulse) |
| [Sunmeat.Nexus](https://github.com/sunmeat/nexus) | HTTP-запити та взаємодія з API | [NuGet](https://www.nuget.org/packages/Sunmeat.Nexus) |
| [Sunmeat.Lens](https://github.com/sunmeat/lens) | Аналіз коду та візуалізація архітектури | [NuGet](https://www.nuget.org/packages/Sunmeat.Lens) · [Roslyn](https://www.nuget.org/packages/Sunmeat.Lens.Roslyn) · [Raster](https://www.nuget.org/packages/Sunmeat.Lens.Raster) |
| [Sunmeat.Guard](https://github.com/sunmeat/guard) | Валідація та перевірка аргументів | [NuGet](https://www.nuget.org/packages/Sunmeat.Guard) |
| [Sunmeat.Diff](https://github.com/sunmeat/diff) | Порівняння даних і патчі | [NuGet](https://www.nuget.org/packages/Sunmeat.Diff) |
| [Sunmeat.Morph](https://github.com/sunmeat/morph) | Зіставлення та перетворення об’єктів | [NuGet](https://www.nuget.org/packages/Sunmeat.Morph) |
| [Sunmeat.Forge](https://github.com/sunmeat/forge) **(цей проєкт)** | Синтетичні та тестові дані | [NuGet](https://www.nuget.org/packages/Sunmeat.Forge) |
| [Sunmeat.Signal](https://github.com/sunmeat/signal) | Багатоканальні сповіщення | [NuGet](https://www.nuget.org/packages/Sunmeat.Signal) · [Extensions.DependencyInjection](https://www.nuget.org/packages/Sunmeat.Signal.Extensions.DependencyInjection) |
| [Sunmeat.Vault](https://github.com/sunmeat/vault) | Криптографія та зберігання секретів | [NuGet](https://www.nuget.org/packages/Sunmeat.Vault) |
| [Sunmeat.Portal](https://github.com/sunmeat/portal) | Файлові системи, сховища та резервні копії | [NuGet](https://www.nuget.org/packages/Sunmeat.Portal/) |
| [Sunmeat.Scribe](https://github.com/sunmeat/scribe) | Створення та обробка документів | [NuGet 1.0.0](https://www.nuget.org/packages/Sunmeat.Scribe/1.0.0) |
| [Sunmeat.Flux](https://github.com/sunmeat/flux) | Внутрішньопроцесний Mediator, CQRS та Event Bus | [NuGet 1.0.0](https://www.nuget.org/packages/Sunmeat.Flux/) |
| [Sunmeat.Synapse](https://github.com/sunmeat/synapse) | Єдиний API для хмарних і локальних ШІ-моделей, маршрутизація та контроль витрат | [NuGet 1.0.0](https://www.nuget.org/packages/Sunmeat.Synapse/) |

[Усі опубліковані пакети](https://www.nuget.org/profiles/sunmeat) · [Сайт екосистеми](https://sunmeat.dev/dotnet)


---

## ❤️ Підтримайте проєкт

Sunmeat.Forge — безкоштовне програмне забезпечення
з відкритим вихідним кодом, яке створює та підтримує
незалежний розробник.

Якщо Forge заощаджує ваш час, спрощує тестування
або допомагає створювати кращі застосунки,
ви можете підтримати його подальший розвиток.

Створення безкоштовних інструментів для розробників
потребує часу, зусиль, допитливості та ресурсів.

Ваша підтримка допомагає фінансувати:

- Нові генератори та реалістичні синтетичні набори даних.
- Нові мови й міжнародну локалізацію.
- Покращення продуктивності та оптимізацію.
- Документацію, приклади й автоматизовані тести.
- Довгострокову підтримку та сумісність.
- Інструменти розробки, інфраструктуру та підписки
  на сервіси штучного інтелекту, зокрема ChatGPT.
- Нові відкриті .NET-бібліотеки для спільноти.

Кожен внесок, незалежно від його розміру, має значення.

Навіть невеликий донат може допомогти перетворити
наступну ідею на ще один безкоштовний інструмент
для розробників.

Якщо ця бібліотека заощадила вам годину,
ви можете допомогти розробникові створити наступну.

[![Підтримати розробку](https://img.shields.io/badge/Support_development-EA4AAA?style=for-the-badge&logo=githubsponsors&logoColor=white)](https://sunmeat.dev/support)
[![Patreon](https://img.shields.io/badge/Patreon-000000?style=for-the-badge&logo=patreon&logoColor=white)](https://www.patreon.com/sunmeat)
[![Monobank](https://img.shields.io/badge/Monobank-181717?style=for-the-badge&logoColor=white)](https://send.monobank.ua/2YRyvEGWAn)
[![Зірка на GitHub](https://img.shields.io/badge/Star_on_GitHub-181717?style=for-the-badge&logo=github&logoColor=white)](https://github.com/sunmeat/forge)
[![Сайт розробника](https://img.shields.io/badge/sunmeat.dev-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://sunmeat.dev/)


Фінансова підтримка є цілком добровільною.
Усі можливості бібліотеки залишаються безкоштовними
та відкритими.

Ви також можете підтримати проєкт, поставивши зірочку
на GitHub, повідомивши про помилки, долучившись до
розробки або розповівши про Forge іншим розробникам.


---

**Створено з допитливістю. Відкрито для спільноти.**

Copyright © 2026 Oleksandr Zahoruiko · [sunmeat.dev](https://sunmeat.dev/)
