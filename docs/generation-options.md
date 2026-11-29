# Generation policy

[Українська](uk/generation-options.md) · [README](../README.md)

`ForgeOptions` captures locale, a 64-bit seed, and a fixed `DateOnly` reference date. Defaults allow 1,000,000 batch rows, 4,096 value visits per row, depth 12, at most 32 items per nested collection, and 64 constraint attempts. Ordinary automatic collections contain one to four items unless a smaller bound or a recursive element applies. `TreatDefaultValuesAsMissing` is disabled by default; enable it to replace non-nullable value-type defaults during `PopulateMissing`. For deterministic retries keep user callbacks pure. [Streaming](streaming.md) · [Determinism](deterministic-generation.md)

`EnableContextualRelationships` is enabled by default and controls conservative same-object inference. [Contextual relationships](semantic-recognition.md#contextual-relationships)
