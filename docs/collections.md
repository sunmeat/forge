# Collections and graph limits

[Українська](uk/collections.md) · [README](../README.md)

Forge creates single-dimensional arrays, List, HashSet, Dictionary, ImmutableArray and ImmutableList and supports the corresponding common generic interfaces. Dictionary keys retry when a sample collides. Hash sets follow set semantics. Recursive nullable members become null and directly recursive element collections become empty. A required recursive member fails with its member path. Use `MaxDepth` and `MaxNodes` to restrict the traversal of unknown model shapes.
