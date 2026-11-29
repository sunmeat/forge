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
