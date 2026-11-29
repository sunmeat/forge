# Generation policy

[Українська](uk/generation-options.md) · [README](../README.md)

`ForgeOptions` captures locale, a 64-bit seed, and a fixed `DateOnly` reference date. Defaults allow 1,000,000 batch rows, 4,096 value visits per row, depth 12, at most 32 items per nested collection, and 64 constraint attempts. Ordinary automatic collections contain one to four items unless a smaller bound or a recursive element applies. For deterministic retries keep user callbacks pure. [Streaming](streaming.md) · [Determinism](deterministic-generation.md)
