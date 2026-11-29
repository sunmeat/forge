# Boundary fixtures

[Українська](uk/edge-cases.md) · [README](../README.md)

`ForgeFixtures.Integers` returns both limits of Int32 plus -1, zero and one. `ForgeFixtures.Text` covers empty strings, whitespace, nonbreaking spaces, combining marks, Cyrillic, CJK and an emoji sequence. Treat these as targeted cases, and add domain-specific boundaries with typed rules.

`Forge.EdgeCases<T>()` (also `ForgeFixtures.EdgeCases<T>()`) provides typed scalar boundaries, including signed/unsigned integers, decimal, floating-point infinities and NaN, dates, time, GUIDs, text, enum values, and nullable scalars. Floating-point special values may be rejected by export formats; use them for targeted tests. `ForgeFixtures.EdgeCases<TModel, TValue>(factory)` projects values into a model. `ForgeFixtures.Around(18, 65)` returns 17, 18, 19, 64, 65 and 66; `InvalidIntegers(18, 65)` returns 17 and 66. Unrepresentable neighbors are omitted and duplicates removed.
