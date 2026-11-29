# Streaming generation

[Українська](uk/streaming.md) · [README](../README.md)

`ForgeGenerator.Stream` and `ForgeRuleGenerator.Stream` reserve a deterministic operation seed and enumerate lazily from row zero. The exporter accepts this enumerable directly. Normal streaming keeps only row-local traversal state. A unique rule retains accepted keys in memory, while related datasets materialize tables. Use a cancellation token on generation and export. `MaxRows` limits the logical dataset size. The caller controls the output path and storage capacity.
