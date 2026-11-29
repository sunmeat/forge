# Public object generation

[Українська](uk/object-generation.md) · [README](../README.md)

Forge generates readable model data from public constructors, public fields and public setters, including `init`. Constructor choice favours named parameters matching public members, then greater arity and a stable signature tie-breaker. Positional records and read-only state backed by constructor parameters work without rules. Forge checks the public member values before invoking the constructor. Ignored constructor parameters require a default. Required ignored members need a constructor that guarantees their initialization.

`Populate` writes generated values to mutable public members. `PopulateMissing` considers only nulls and empty strings missing by default. It preserves existing values, including `0`, `false`, `Guid.Empty` and explicitly assigned nullable values. Set `TreatDefaultValuesAsMissing = true` in `ForgeOptions` to also replace defaults of non-nullable value types. It skips ignored, read-only and `init`-only members. Public setters and constructors may perform application side effects. Use models intended for fixture construction. [Limits](generation-options.md)
