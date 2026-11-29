# Fluent rules

[Українська](uk/fluent-configuration.md) · [README](../README.md)

`For<T>()` configures a root type. Select a field or property with `Rule`; then use `Value`, `Use`, `Between`, `Probability` or `Sequential`. Add `When` for conditional custom values. If a condition is false the automatic generator supplies the member. `Require` retries the whole row with a deterministic attempt seed. `Build` freezes the rules. `Use` accepts selectors for dependencies, which are resolved before the callback. It supports computing immutable constructor arguments. [Custom generators](custom-generators.md)
