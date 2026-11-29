# Fluent-правила

[English](../fluent-configuration.md) · [README](../../README.uk.md)

`For<T>()` налаштовує кореневий тип. Виберіть поле або властивість через `Rule`, потім використайте `Value`, `Use`, `Between`, `Probability` або `Sequential`. Для умовних значень додайте `When`. Якщо умова хибна, застосовується автоматичний генератор. `Require` повторює весь рядок із відтворюваним seed спроби. `Build` фіксує правила. `Use` приймає селектори залежностей, які обчислюються перед викликом функції. Це також працює з аргументами незмінних конструкторів. [Власні генератори](custom-generators.md)

## Додаткові правила

```csharp
using Sunmeat.Forge;

var rows = Forge.Create(42).For<Order>()
    .Rule(x => x.Id).Sequential(100L).Unique()
    .Rule(x => x.Status).Weighted(("New", 7), ("Paid", 3))
    .Rule(x => x.Note).OneOf("Gift", "Standard").NullProbability(0.2)
    .Rule(x => x.Quantity).Between(1, 10)
    .Rule(x => x.Total).Compute(row => row.Get<int>(nameof(Order.Quantity)) * 15m, x => x.Quantity)
    .Generate(10);
Console.WriteLine(rows.Count);

record Order(long Id, string Status, string? Note, int Quantity, decimal Total);
```

- `OneOf` вибирає рівномірно, а `Weighted` — за відносними вагами. Обидва методи копіюють масив; ваги мають бути скінченними, невід’ємними, з додатною скінченною сумою.
- `Compute` є псевдонімом `Use` з оголошеними залежностями. `When(predicate, selectors)` підтримує залежності умови, а `Otherwise` та `OtherwiseUse` задають альтернативну гілку. Усі оголошені залежності обчислюються перед правилом. Без альтернативи хибна умова запускає автоматичну генерацію.
- `NullProbability(p)` застосовується перед вибором гілки й працює для nullable-членів, зокрема при автоматичній генерації. Додатна ймовірність заборонена для членів без підтримки null; null враховується під час перевірки унікальності.
- `Ignore(selector)` або `Rule(selector).Ignore()` зберігає ініціалізоване значення змінюваного необов’язкового члена, не пов’язаного з конструктором. Такий член не може мати інших правил або бути залежністю. Для аргументів конструктора використовуйте `Value`.
- `Between` також підтримує long, double і float; `Sequential` підтримує long. `Normal`, `LogNormal`, `Exponential`, `Triangular`, `Binomial` та `Poisson` відкривають наявні статистичні методи безпосередньо.
- Викликайте `Generate()` або `Stream(count)` безпосередньо на побудовнику чи правилі. `Build()` залишається зручним для повторного використання.

Для рядкових членів `.Pattern("ORD-####-??")` та `.Regex("[A-Z]{3}[0-9]{5}")` компілюють обмежені генератори для повторного використання. [Маски та Regex](generator-catalog.md)
