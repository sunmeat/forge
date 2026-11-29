# Deterministic generation

[Українська](uk/deterministic-generation.md) · [README](../README.md)

Reproduce fixtures with package version, locale catalog content, model shape, locale, seed, reference date and operation order held fixed. The same lazy stream can be enumerated again and follows its reserved operation seed. Each new operation takes the next seed, even when it reserves a stream you never enumerate. A batch reuses row indexes from zero. Parallel calls allocate operation seeds atomically and scheduling determines which caller receives which seed. For reproducible parallel work use independent generators with distinct predefined seeds. Avoid ambient state in custom callbacks. Floating-point transformations can have small last-bit changes across CPU and runtime implementations.
