# Синтетичні часові ряди

[English](../time-series.md) · [README](../../README.uk.md)

```csharp
using Sunmeat.Forge;

var forge = Forge.Create(42);
var readings = forge.StreamTimeSeries(365, new ForgeTimeSeriesOptions
{
    Start = new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero),
    Step = TimeSpan.FromDays(1),
    InitialValue = 100,
    TrendPerStep = 0.2,
    SeasonalPeriod = 7,
    SeasonalAmplitude = 10,
    NoiseStandardDeviation = 2,
    AnomalyProbability = 0.03,
    AnomalyMagnitude = 25,
    MissingProbability = 0.02
});
foreach (var point in readings.Take(5)) Console.WriteLine(point);
```

`Forge.TimeSeries` або `forge.TimeSeries` створює список, а `StreamTimeSeries` підтримує ліниву ітерацію з постійним обсягом пам’яті для генерації. Методи приймають кількість рядків, параметри та токен скасування. Час починається із заданої миті або базової дати генератора опівночі UTC, зберігає фіксоване зміщення та зростає на додатний TimeSpan. Це фіксований часовий інтервал, а не календарний розклад із переходом на літній час.

Очікуване значення в індексі i (від нуля): InitialValue + TrendPerStep * i + SeasonalAmplitude * sin(2π * (i mod SeasonalPeriod) / SeasonalPeriod). Шум незалежний гаусівський із заданим стандартним відхиленням. Пропущені спостереження зберігають час і очікуване значення, але Value дорівнює null. Серед наявних спостережень аномалії виникають із заданою ймовірністю та додають або віднімають AnomalyMagnitude з однаковою ймовірністю. IsAnomaly позначає додані аномалії, а не статистично виявлені викиди. Ймовірності задають незалежні випробування, а не точну кількість. Прихованого обрізання, автокореляції, календарної сезонності чи реальної моделі ринку або датчика немає.

Параметри є незмінними записами. Потік резервує seed операції та відтворюється за однакової конфігурації. Числа з рухомою комою можуть незначно відрізнятися між середовищами виконання. Кількість обмежена MaxRows; неправильні параметри й переповнення часу виявляються до ітерації, нескінченні обчислені значення викликають FORGE_SERIES_VALUE. Наявні методи ForgeExport можуть експортувати записи спостережень. Пропуски серіалізуються як null або відповідно до формату.
