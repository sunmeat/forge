# Unique values

[Українська](uk/unique-values.md) · [README](../README.md)

`.Unique()` tracks only accepted rows within one batch or stream enumeration. Supply a comparer such as `StringComparer.OrdinalIgnoreCase` for strings. `Sequential()` yields a predictable first key and advances according to row index. A constant unique value fails on the second row once the attempt budget is exhausted. A new batch starts a new uniqueness scope. To enforce composite uniqueness use a computed member representing the composite value, then mark that member unique.
