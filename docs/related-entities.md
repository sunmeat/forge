# Related entities

[Українська](uk/related-entities.md) · [README](../README.md)

`Dataset()` registers a type and row count per table. Specify parent key readers and child key member selectors. The builder sorts tables by dependencies, checks non-null distinct parent keys and inserts foreign keys before child construction. `OneToMany` samples existing parent keys with replacement. `OneToOne` assigns distinct keys. `Optional` supports nullable value-type keys, including empty parent tables. `ManyToMany` supports a join entity with distinct key pairs. It rejects a join count larger than the Cartesian product. Hierarchies with self-references and mutually cyclic dependencies require a user-designed scenario. [Example](../README.md)
