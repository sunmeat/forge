# Testing fixtures

[Українська](uk/fixtures.md) · [README](../README.md)

Use `Stream` or `Generate` for normal examples, rule constraints for required business data and `ForgeFixtures` for edge or rejection cases. Keep a separate seed per test to avoid depending on test execution order. A controller or parser test should check the behavior expected from each generated case rather than asserting that generation never fails.

For typed boundaries use `Forge.EdgeCases<T>()`; for mixed positive and negative model fixtures with violation metadata use `forge.Invalid<T>()`. [Boundary fixtures](edge-cases.md) · [Invalid fixtures](invalid-data.md)
