# E-commerce sample

[Українська](uk/scenarios.md) · [README](../README.md)

The Playground generates customers and orders. The order constructor receives a foreign key selected from the existing customer table. The `--examples` run writes both tables to `dataset.json`, SQL for orders and a three-row offline preview. For another domain, register your own types and declare their relationship keys. [Screenshots](html-reports.md)

## Built-in scenarios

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

| Scenario | Typed tables | Consistency |
| --- | --- | --- |
| ECommerce | Customer, StoreProduct, StoreOrder, OrderLine | Product prices match lines; totals sum the lines; unique local SKU and valid keys |
| University | Student, Instructor, Course, Enrollment | Unique student-course pairs; existing instructor; grades 0–100 |
| Library | LibraryMember, LibraryBook, Loan | Existing book and member; due date and optional return |
| HumanResources | Department, Employee, Payroll | Existing department; one monthly gross payroll per employee; amount and currency match salary |
| Blog | BlogAuthor, BlogPost, BlogComment | Existing author and post; comments on or after publication |
| Inventory | Warehouse, InventoryProduct, StockPosition, StockMovement | Distinct warehouse-product pairs; receipt before issue; nonnegative balance equals ledger sum |

Models are immutable records nested in ForgeScenarios. Access the read-only table containers with Table<T>(). Each scenario reserves one operation seed, uses generator locale and reference date, assigns local sequential IDs, checks combined MaxRows before allocation, and observes cancellation. Counts may be zero if required parents and key spaces are sufficient. Built-in scenarios use explicit domain factories, not custom registry or Fluent rules; use the general dataset builder for custom models. The results are materialized, not streaming. Library loans represent history, not exclusive physical-copy availability; payroll is gross, not a tax simulation; inventory has two movements per position; store prices are synthetic and do not include taxes or shipping. University grades and dates are fixture examples, not academic regulations.

## Extended scenarios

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

| Scenario | Typed tables | Consistency |
| --- | --- | --- |
| Hotel | HotelGuest, HotelRoom, HotelBooking | Nonoverlapping room stays in 30 three-day slots per room, guest capacity, nightly rate times nights |
| Restaurant | DiningTable, MenuItem, RestaurantCheck, RestaurantLine | Party size within capacity, line prices match menu, bill total sums lines |
| CustomerSupport | SupportCustomer, SupportAgent, SupportTicket, SupportMessage | Valid assignments, closure status/date, initial customer message |
| OnlineLearning | OnlineLearner, OnlineCourse, OnlineLesson, LessonProgress | Unique learner-lesson pairs, lesson order within course, score and completion date only for completed lessons |
| Logistics | LogisticsCustomer, LogisticsHub, Parcel, TrackingEvent | Distinct hub IDs, unique tracking numbers, three chronological events per delivered parcel |
| Cinema | CinemaMovie, CinemaAuditorium, CinemaScreening, CinemaTicket | One screening per hall per day within 90 days, unique seats, capacity and ticket price |

There are 12 built-in scenarios and 44 typed models in total. Hotel checkout is exclusive; booking count cannot exceed 30 times room count. Cinema screening count cannot exceed 90 times hall count and tickets cannot exceed screenings times seatsPerAuditorium. Restaurant checks are historical bills, not a reservation calendar; menu item names and status labels are fixed English fixture vocabulary. Logistics generates delivered parcels only and does not model geographic routes. Online learning does not enforce prerequisites or course enrollment. All scenarios honor the combined row limit and cancellation, and use the generator seed and locale for supported profile, geography and currency values.
