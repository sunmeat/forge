# Random number streams

[Українська](uk/randomness.md) · [README](../README.md)

The generator selects a 64-bit seed once. A SplitMix64 stream supplies repeatable per-row values. `Long` uses rejection sampling to avoid modulo bias, including the signed 64-bit full range. GUIDs set version and variant bits. These random streams are for fixtures. Call `RandomNumberGenerator` from your application when cryptographic randomness is required.
