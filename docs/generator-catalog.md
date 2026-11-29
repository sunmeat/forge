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
