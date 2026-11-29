# Semantic recognition

[Українська](uk/semantic-recognition.md) · [README](../README.md)

Forge normalizes case and punctuation before recognizing aliases. For example, `full_name`, `FullName` and `display-name` use a localized full name. `ContactEmail` uses the row profile. `BirthDate`, `DateOfBirth` and `Dob` share its birth date. The owner type distinguishes `Product.Name` and `Company.Name` from the generic person-name convention. For an unfamiliar string name Forge emits an example marker. Type remains authoritative, so `Age` only receives a computed age when it has the supported integer type. Set an explicit rule for domain-specific names. [Fluent API](fluent-configuration.md)

Override recognition for a specific member and type with `RegisterSemantic<T>`, or for a particular model with `RegisterMember`. Explicit Fluent rules and relationship keys take priority. [Custom generators](custom-generators.md)

## Contextual relationships

By default, compatible members of a constructed object are generated together. With integer `Quantity` or `Units` and decimal `UnitPrice`, `PricePerUnit` or `Price`, Forge derives decimal `Subtotal`, `LineTotal`, `Total` or `TotalAmount` by multiplication. Automatic int quantities paired with a price range from 1 to 20; unit prices have two decimal places. Generic totals are not inferred when recognized tax, discount or fee members exist: use explicit Fluent rules for accounting formulas. Price and quantity overrides feed the derived result; an explicit rule or registered generator for the total takes priority.

Order, shipment and delivery dates; created/updated dates; start/end dates; validity and employment intervals are linked when compatible source members exist. Subsequent dates add 1–14 synthetic days; at the representable date limit they retain the source date. Date types must match. An integer age uses a sibling DateOnly birth date and the reference date. Company/employer aliases and job/occupation aliases share their canonical string within an object. This does not model real employers or job suitability.

These conventions apply to automatic object construction, not existing-object population or standalone scalar calls. They do not infer relationships across unrelated objects or collections. Ignored or unavailable sources are skipped; explicit dependency cycles fail with FORGE_DEPENDENCY. Disable inference with `ForgeOptions.EnableContextualRelationships = false`. For domain-specific semantics use Fluent rules and registered generators.
