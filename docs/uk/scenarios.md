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

## Розширені сценарії

```csharp
using Sunmeat.Forge;
using static Sunmeat.Forge.ForgeScenarios;

var scenarios = Forge.Create(42, "uk-UA").Scenarios();
var hotel = scenarios.Hotel();
var restaurant = scenarios.Restaurant();
var support = scenarios.CustomerSupport();
var learning = scenarios.OnlineLearning();
var logistics = scenarios.Logistics();
var cinema = scenarios.Cinema();
ForgeExport.Save(hotel.Table<HotelBooking>(), "bookings.json");
```

| Сценарій | Типізовані таблиці | Узгодженість |
| --- | --- | --- |
| Hotel | HotelGuest, HotelRoom, HotelBooking | Неперетинні проживання у 30 триденних слотах на номер, місткість і тариф за ніч |
| Restaurant | DiningTable, MenuItem, RestaurantCheck, RestaurantLine | Місткість столу, ціни меню та сума чека |
| CustomerSupport | SupportCustomer, SupportAgent, SupportTicket, SupportMessage | Коректні призначення, статус і дата закриття, початкове повідомлення |
| OnlineLearning | OnlineLearner, OnlineCourse, OnlineLesson, LessonProgress | Унікальні пари учень-урок, порядок уроків, оцінка й дата лише після завершення |
| Logistics | LogisticsCustomer, LogisticsHub, Parcel, TrackingEvent | Різні вузли, унікальні номери, три хронологічні події доставки |
| Cinema | CinemaMovie, CinemaAuditorium, CinemaScreening, CinemaTicket | Один сеанс на зал на день протягом 90 днів, унікальні місця, місткість і ціна |

Загалом доступні 12 сценаріїв і 44 типізовані моделі. Дата виїзду з готелю не включається до проживання; кількість бронювань не перевищує 30 на номер. Кількість сеансів не перевищує 90 на зал, а квитків — добуток кількості сеансів і місць. Ресторанні чеки є історією, а не календарем бронювань; назви меню та статуси є фіксованою англомовною лексикою. Логістика генерує лише доставлені посилки, без географічних маршрутів. Онлайн-навчання не моделює передумови чи реєстрацію на курси. Усі сценарії враховують загальний ліміт рядків, скасування, seed і локаль для підтримуваних профілів, географії та валют.
