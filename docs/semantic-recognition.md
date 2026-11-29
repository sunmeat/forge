# Semantic recognition

[Українська](uk/semantic-recognition.md) · [README](../README.md)

Forge normalizes case and punctuation before recognizing aliases. For example, `full_name`, `FullName` and `display-name` use a localized full name. `ContactEmail` uses the row profile. `BirthDate`, `DateOfBirth` and `Dob` share its birth date. The owner type distinguishes `Product.Name` and `Company.Name` from the generic person-name convention. For an unfamiliar string name Forge emits an example marker. Type remains authoritative, so `Age` only receives a computed age when it has the supported integer type. Set an explicit rule for domain-specific names. [Fluent API](fluent-configuration.md)

Override recognition for a specific member and type with `RegisterSemantic<T>`, or for a particular model with `RegisterMember`. Explicit Fluent rules and relationship keys take priority. [Custom generators](custom-generators.md)
