# Boundary fixtures

[Українська](uk/edge-cases.md) · [README](../README.md)

`ForgeFixtures.Integers` returns both limits of Int32 plus -1, zero and one. `ForgeFixtures.Text` covers empty strings, whitespace, nonbreaking spaces, combining marks, Cyrillic, CJK and an emoji sequence. Treat these as targeted cases, and add domain-specific boundaries with typed rules.
