# Testing fixtures

[Українська](uk/fixtures.md) · [README](../README.md)

Use `Stream` or `Generate` for normal examples, rule constraints for required business data and `ForgeFixtures` for edge or rejection cases. Keep a separate seed per test to avoid depending on test execution order. A controller or parser test should check the behavior expected from each generated case rather than asserting that generation never fails.
