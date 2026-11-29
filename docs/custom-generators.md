# Custom generators

[Українська](uk/custom-generators.md) · [README](../README.md)

A `Use` callback gets a `ForgeContext` with its own partition of the row's random state. Call its number, date, locale or distribution helpers. Declare dependent member selectors and read their values with `Get`. For repeatable results keep callbacks pure, and make them safe to share if a frozen rule set is called concurrently. Member dependencies are checked for cycles when constructing rows.

## Instance registrations

```csharp
using Sunmeat.Forge;

var forge = Forge.Create(42)
    .RegisterFactory<Money>(row => new Money(row.Decimal(10, 1000), "EUR"))
    .RegisterSemantic("Nickname", row => row.FirstName());
var money = forge.Generate<Money>();
Console.WriteLine(money.Currency);

record Money(decimal Amount, string Currency);
```

Use `Register<T>(Func<ForgeContext, T>)`, `RegisterFactory<T>`, or an implementation of `IForgeGenerator<T>` for an exact type. `RegisterMember<TModel, TValue>` selects a direct writable or constructor-bound member of an exact model; `RegisterSemantic<T>` matches a normalized name and compatible type. Re-registering a key replaces its previous generator. Registrations are isolated per instance and are captured when a generation operation or stream is created. Register before generating. Callbacks are trusted code; keep them pure and thread-safe and do not recursively invoke the generator. They can use context helpers but do not have declared member dependencies: use Fluent `Use` for those.

Precedence: assigned relationship keys, applicable explicit Fluent rules, registered member, registered semantic name, registered exact type (nullable underlying type fallback), built-in recognition and ordinary type generation. A whole-object factory is skipped when explicit root member rules or relationship keys must be applied. Direct convenience methods and `Sample` use their built-in helpers, not the registry. A null result for a non-nullable contract fails with `FORGE_GENERATOR_VALUE`; callback exceptions propagate.
