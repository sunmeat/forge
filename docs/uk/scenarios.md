# Приклад інтернет-магазину

[English](../scenarios.md) · [README](../../README.uk.md)

Playground створює клієнтів і замовлення. Конструктор замовлення отримує зовнішній ключ із наявної таблиці клієнтів. `--examples` записує обидві таблиці до `dataset.json`, SQL для замовлень і автономний перегляд трьох рядків. Для іншої предметної області зареєструйте свої типи й оголосіть ключі зв’язків. [Знімки](html-reports.md)

## Вбудовані сценарії

```csharp
using Sunmeat.Forge;
using static Sunmeat.Forge.ForgeScenarios;

var forge = Forge.Create(42, "uk-UA");
var shop = forge.Scenarios().ECommerce(customers: 20, products: 30, orders: 100, linesPerOrder: 2);
var orders = shop.Table<StoreOrder>();
var lines = shop.Table<OrderLine>();
ForgeExport.Save(orders, "orders.json");
ForgeExport.Save(lines, "order-lines.csv");

var university = forge.Scenarios().University();
var library = forge.Scenarios().Library();
var hr = forge.Scenarios().HumanResources();
var blog = forge.Scenarios().Blog();
var inventory = forge.Scenarios().Inventory();
```

| Сценарій | Типізовані таблиці | Узгодженість |
| --- | --- | --- |
| ECommerce | Customer, StoreProduct, StoreOrder, OrderLine | Ціни товарів збігаються з рядками; сума замовлення дорівнює сумі рядків; унікальні локальні SKU та ключі |
| University | Student, Instructor, Course, Enrollment | Унікальні пари студент-курс; наявний викладач; оцінки 0–100 |
| Library | LibraryMember, LibraryBook, Loan | Наявні книжка та читач; термін і необов’язкова дата повернення |
| HumanResources | Department, Employee, Payroll | Наявний відділ; одна місячна виплата на працівника; сума й валюта відповідають зарплаті |
| Blog | BlogAuthor, BlogPost, BlogComment | Наявні автор і допис; коментарі не раніше публікації |
| Inventory | Warehouse, InventoryProduct, StockPosition, StockMovement | Унікальні пари склад-товар; надходження перед видачею; невід’ємний залишок дорівнює сумі рухів |

Моделі є незмінними записами, вкладеними у ForgeScenarios. Таблиці доступні лише для читання через Table<T>(). Кожен сценарій резервує seed операції, використовує локаль і базову дату, задає локальні послідовні ID, перевіряє загальний MaxRows до виділення пам’яті та підтримує скасування. Нульові кількості дозволені за достатньої кількості батьківських записів і пар ключів. Вбудовані сценарії використовують явні фабрики, а не власні реєстрації або Fluent-правила; для власних моделей використовуйте загальний побудовник наборів. Результати матеріалізовані. Позики бібліотеки є історією, а не обліком доступності окремих примірників; зарплата валова, без податків; склад має два рухи на позицію; ціни магазину синтетичні, без податків і доставки. Оцінки та дати університету є тестовими прикладами, а не академічними правилами.
