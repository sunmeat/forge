# Architecture and comparison

[Українська](uk/architecture.md) · [README](../README.md)

The core uses immutable options, a shared weak reflection contract cache and row-local generation state. One operation reservation is atomic. Object generation resolves configured dependencies before construction and commits uniqueness after row constraints pass. Each locale catalog loads from its own embedded resource on first use and is cached for subsequent generators. Export sinks enumerate once and never open network connections.

| Tool | Focus | Reviewed license |
| --- | --- | --- |
| Bogus 35.6.5 | Localized faker providers and typed rules | [MIT and bundled data notices](https://github.com/bchavez/Bogus/blob/70fd9acc9491058b77283a65f1fb7873483f6bd7/LICENSE) |
| AutoFixture 4.18.1 | Object graphs and unit-test specimens | [MIT](https://www.nuget.org/packages/AutoFixture/4.18.1) |
| Faker.Net 2.0.163 | Localized name and address primitives | [MIT](https://github.com/oriches/faker-cs/blob/master/LICENSE) |
| NBuilder 6.1.0 | Fluent construction of object lists | [LGPL in 6.1.0 package metadata](https://www.nuget.org/packages/NBuilder/6.1.0) |
| GenFu 1.6.0 | Convention-based generation of example objects | [MS-RL](https://github.com/MisterJames/GenFu/blob/master/LICENSE.txt) |
| FsCheck 3.6.0 | Property tests, random input and shrinking | [BSD-3-Clause](https://www.nuget.org/packages/FsCheck/3.6.0) |

The benchmark project uses Bogus, AutoFixture and Faker.Net. NBuilder was evaluated as a project and excluded from the executable benchmark due to its separate license terms. Forge uses its own algorithms and vocabulary. [Measurements](benchmarks.md)
