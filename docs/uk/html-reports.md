# Автономний перегляд і знімки Playground

[English](../html-reports.md) · [README](../../README.uk.md)

`ForgeExport.HtmlPreview` створює автономний перегляд до 100 екранованих тестових рядків. Команда `dotnet run --project samples/Forge.Playground -- --examples reports` створює зразок звіту й дані, показані на знімках.

![Інтерактивна консоль](../screenshots/console-demo.png)

![Приклади локалей](../screenshots/localization.png)

![Згенерований об’єкт](../screenshots/object-generation.png)

![Пов’язані клієнти й замовлення](../screenshots/related-dataset.png)

![Автономний HTML-перегляд](../screenshots/html-report.png)

![Вибірка нормального розподілу](../screenshots/distributions.png)

## Профілювання даних і повні HTML-звіти

```csharp
using Sunmeat.Forge;

var dataset = Forge.Create(42, "uk-UA").Scenarios().ECommerce();
var statistics = ForgeExport.Analyze(dataset);
var html = ForgeExport.HtmlReport(statistics, "E-commerce quality report");
File.WriteAllText("report.html", html);

var series = Forge.Create(42).StreamTimeSeries(1000);
var seriesHtml = ForgeExport.HtmlReport(series, "Time series");
```

`ForgeExport.Analyze(rows)` або `Analyze(dataset)` обчислює типізований ForgeReport за один прохід із політикою JSON-експорту (включно з ForgeIgnore). Для кожного стовпця верхнього рівня підраховуються наявні, null, відсутні й порожні рядки, кількість скінченних чисел, мінімум, максимум, середнє, різні ненульові короткі JSON-представлення та до п'яти найчастіших збережених значень. Пропуски — null або відсутні поля; порожні рядки рахуються окремо. Вкладені об'єкти й масиви залишаються JSON-значеннями. Кількість різних значень точна лише коли DistinctIsLowerBound є false; довгі значення понад 512 одиниць UTF-16 або значення за межею ліміту не додаються, але частоти збережених значень точні. Числова статистика використовує double та пропускає числа поза його скінченним діапазоном. Нескінченні CLR-значення, які відхиляє JSON-серіалізатор, не підтримуються.

Гістограми мають до восьми інтервалів за першими NumericSampleSize скінченними спостереженнями, а не випадковою вибіркою чи всіма даними. Комірки перегляду скорочуються до 512 одиниць UTF-16 і трикрапки. Порожній набір не має виведених стовпців. Типові межі: мільйон рядків сумарно, 128 стовпців на таблицю, 10 рядків перегляду, 256 різних значень та 512 числових спостережень на стовпець; налаштування через ForgeReportOptions. Перевищення меж рядків, стовпців або таблиць викликає помилку. Аналіз підтримує скасування. HTML-звіт автономний, із екрануванням, CSP, світлою/темною темою, адаптивними таблицями, смугами частот і розгортанням перегляду. Скриптів, мережевих запитів та зовнішніх ресурсів немає. Статистику можна серіалізувати окремо. Попередній HtmlPreview не змінено.
