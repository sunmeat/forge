# Generator catalog

[Українська](uk/generator-catalog.md) · [README](../README.md)

| Category | Available generators |
| --- | --- |
| People | Given and family names, full name, username, age and birth date, correlated profiles |
| Place | City, country, region, postal code, fictional street line |
| Internet | Reserved example-domain email and URL, reserved or masked phone |
| Business | Company and product names, job titles, currency codes, fixture prices, descriptions and SKU strings |
| Scalar | Integers, decimal and floating-point values, Boolean, enum, Unicode character, GUID, dates and time values |
| Statistical | Uniform, normal, log-normal, Bernoulli, binomial, Poisson, exponential, triangular, weighted choice |
| Model | Public object, nested members, common collections and record constructor generation |

Use `Forge` for one-shot calls or the `ForgeContext` supplied to `ForgeGenerator.Sample` for multiple values sharing the same profile. No dependency injection registrations are required.

Direct static calls accept a locale for localized values, e.g. `Forge.FirstName("uk-UA")`. Use the same method without a locale on an independent `ForgeGenerator` to retain its seed, reference date and locale. Direct calls include `Username`, `Age`, `BirthDate`, `Country`, `Region`, `PostalCode`, `AddressLine`, `JobTitle`, `Sentence`, `CurrencyCode`, `Url`, `Price`, `Sku`, `Long`, `Double`, `Guid`, `DateBetween`, `Pick` and `Enum`. Each call samples a separate row; use `Person()` or `Sample` for correlated values. `DateBetween` and `Long` use inclusive bounds. Prices are synthetic, not market data.
