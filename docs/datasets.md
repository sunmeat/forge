# Dataset lifecycle

[Українська](uk/datasets.md) · [README](../README.md)

`Build()` materializes related tables. The row budget covers the sum of all tables. `Table<T>()` exposes a read-only container of generated records and preserves their insertion order. Mutable values inside a table retain ordinary C# reference semantics. After changing primary keys or foreign keys in mutable records, the application is responsible for validation. Export parent tables first and child tables next.
