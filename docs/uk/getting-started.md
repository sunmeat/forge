# Початок роботи

[English](../getting-started.md) · [README](../../README.uk.md)

Установіть пакет із [локального джерела NuGet](publishing.md), імпортуйте `Sunmeat.Forge` і викличте `Forge.Generate<Customer>()` для публічної моделі. `Forge.Create(42, "uk-UA")` задає локаль і seed. У [README](../../README.uk.md) є виконувані приклади правил і пов’язаних таблиць.

```shell
dotnet run --project samples/Forge.Playground
dotnet run --project samples/Forge.Playground -- --examples reports
```

Інтерактивна програма запитує локаль, seed і кількість рядків. Команда експорту записує приклади JSON, SQL та автономний HTML-звіт у вказану теку. [Переглянути результати](html-reports.md)

[Генерація об’єктів](object-generation.md) · [Правила](fluent-configuration.md) · [Зв’язки](related-entities.md) · [Потоки](streaming.md) · [Усі посібники](catalog.md)
