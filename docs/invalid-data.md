# Invalid fixture values

[Українська](uk/invalid-data.md) · [README](../README.md)

`InvalidEmails` produces syntactically invalid examples. `InvalidDates` returns the nearest representable values outside inclusive bounds. `OutsideInt32` returns an oversized numeric string. `OversizedText` exceeds a specified length by one character. These operations return explicit negative cases for tests and are separate from normal profile generation.

## Labeled mixed datasets

```csharp
using Sunmeat.Forge;

var cases = Forge.Create(42).Invalid<User>()
    .From(ctx => new User(ctx.Int(18, 65), ctx.Email()))
    .Violate("AGE_RANGE", nameof(User.Age),
        user => user with { Age = 17 },
        user => user.Age < 18 || user.Age > 65)
    .Generate(100, invalidRatio: 0.2);

record User(int Age, string Email);
```

`Forge.Invalid<T>()` or `forge.Invalid<T>()` returns a builder. Supply a fresh baseline using `From`, or let Forge construct the model. Register one or more `Violate(code, member, mutation, isViolation)` rules with distinct codes. Each predicate returns true when the constraint fails. The baseline must pass all registered predicates; negative rows apply one mutation, verify the selected violation, and report every registered violation actually detected in `ForgeTestCase<T>.Violations`. `IsInvalid` refers only to these predicates, not every possible business or framework constraint. Negative row count is rounded to the nearest integer (midpoint away from zero); the rows are evenly interspersed and mutations cycle in registration order. `Stream` snapshots the configuration and seed, supports cancellation and repeats deterministically for pure callbacks. Failed baselines or mutations retry up to MaxAttempts, then fail with FORGE_INVALID_ATTEMPTS. Use fresh objects and pure validators; exceptions from user callbacks propagate. No attributes are required. Forge does not bypass constructors, setters or CLR type safety.
