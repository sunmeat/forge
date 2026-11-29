# Custom generators

[Українська](uk/custom-generators.md) · [README](../README.md)

A `Use` callback gets a `ForgeContext` with its own partition of the row's random state. Call its number, date, locale or distribution helpers. Declare dependent member selectors and read their values with `Get`. For repeatable results keep callbacks pure, and make them safe to share if a frozen rule set is called concurrently. Member dependencies are checked for cycles when constructing rows.
