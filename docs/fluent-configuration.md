# Fluent rules

[Українська](uk/fluent-configuration.md) · [README](../README.md)

`For<T>()` configures a root type. Select a field or property with `Rule`; then use `Value`, `Use`, `Between`, `Probability` or `Sequential`. Add `When` for conditional custom values. If a condition is false the automatic generator supplies the member. `Require` retries the whole row with a deterministic attempt seed. `Build` freezes the rules. `Use` accepts selectors for dependencies, which are resolved before the callback. It supports computing immutable constructor arguments. [Custom generators](custom-generators.md)

## Additional rules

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

- `OneOf` selects uniformly and `Weighted` selects by relative weights; both copy the supplied array. Weights must be finite and nonnegative with a positive finite sum.
- `Compute` is an alias for `Use` with declared dependencies. `When(predicate, selectors)` supports declared condition dependencies, and `Otherwise` / `OtherwiseUse` provide the alternative branch. All declared dependencies are resolved before evaluating the rule. Without an alternative, a false condition uses automatic generation.
- `NullProbability(p)` applies before either branch and works with nullable members, including automatic generation. Positive probabilities are rejected for non-nullable members; null participates in uniqueness checks.
- `Ignore(selector)` or `Rule(selector).Ignore()` preserves initialization of a writable, non-required member that is not constructor-bound. Ignored members cannot have other rules or be dependencies. Use `Value` for constructor arguments.
- `Between` also supports long, double and float; `Sequential` supports long. `Normal`, `LogNormal`, `Exponential`, `Triangular`, `Binomial` and `Poisson` expose existing statistical helpers directly.
- Call `Generate()` or `Stream(count)` directly on the builder or selected member. `Build()` remains useful for reuse.

For string members, `.Pattern("ORD-####-??")` and `.Regex("[A-Z]{3}[0-9]{5}")` compile reusable bounded generators. [Mask and regex syntax](generator-catalog.md#masks-and-regular-expressions)
