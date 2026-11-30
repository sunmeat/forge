# Generator catalog

[Українська](uk/generator-catalog.md) · [README](../README.md)

| Category | Available generators |
| --- | --- |
| People | Given and family names, full name, username, age and birth date, correlated profiles |
| Place | City, country, ISO country code, region, postal code, fictional street line |
| Internet | Reserved example-domain email and URL, reserved or masked phone |
| Business | Company and product names, company suffix, job titles, departments, industries, currency codes, fixture prices, descriptions and SKU strings |
| Text | Localized words, sentences, paragraphs, text by Unicode length, Latin placeholder |
| Scalar | Integers, decimal and floating-point values, Boolean, enum, Unicode character, GUID, dates and time values |
| Statistical | Uniform, normal, log-normal, Bernoulli, binomial, Poisson, exponential, triangular, weighted choice |
| Model | Public object, nested members, common collections and record constructor generation |

Use `Forge` for one-shot calls or the `ForgeContext` supplied to `ForgeGenerator.Sample` for multiple values sharing the same profile. No dependency injection registrations are required.

Direct static calls accept a locale for localized values, e.g. `Forge.FirstName("uk-UA")`. Use the same method without a locale on an independent `ForgeGenerator` to retain its seed, reference date and locale. Direct calls include `Username`, `Age`, `BirthDate`, `Country`, `Region`, `PostalCode`, `AddressLine`, `JobTitle`, `Sentence`, `CurrencyCode`, `Url`, `Price`, `Sku`, `Long`, `Double`, `Guid`, `DateBetween`, `Pick` and `Enum`. Each call samples a separate row; use `Person()` or `Sample` for correlated values. `DateBetween` and `Long` use inclusive bounds. Prices are synthetic, not market data.

## Masks and regular expressions

~~~csharp
using Sunmeat.Forge;

var forge = Forge.Create(42);
Console.WriteLine(forge.Pattern("ORD-####-??"));
Console.WriteLine(forge.Regex(@"[A-Z]{3}-\d{5}"));

var orders = forge.For<Order>()
    .Rule(x => x.Code).Pattern("ORD-########").Unique()
    .Rule(x => x.Sku).Regex("[A-Z]{3}-[0-9]{5}")
    .Generate(100);

record Order(string Code, string Sku);
~~~

Mask tokens: `#` ASCII digit, `?` uppercase ASCII letter, `@` lowercase ASCII letter, `*` uppercase ASCII letter or digit. A backslash escapes the next character; everything else is literal. The same methods are available on Forge, ForgeGenerator and ForgeContext. Fluent rules compile the mask or expression once.

Regex generation supports literals, dot (printable ASCII), positive and negated character classes, ranges (up to 1025 UTF-16 code units), capturing/noncapturing groups, alternation, outer ^ and $ anchors, ASCII subsets of digit/word/whitespace escapes and their complements, escaped metacharacters, ?, *, +, {n}, {n,m}, {n,} and lazy quantifiers. Generated values are verified as full matches against .NET Regex. The generator is not a complete inverse of .NET Regex: lookaround, backreferences, inline options, class subtraction, Unicode categories and other advanced escapes are rejected. Unbounded * and + use at most 8 repetitions, {n,} uses up to min(n+8,256). Input length is capped at 2048 UTF-16 units, output at 4096, repeat count at 256, group depth at 32, expansion work at 100000, and validation at 100 ms. Alternatives and repeat counts are sampled locally, not uniformly across all possible strings. All values are synthetic fixtures, not security tokens.

[Time series](time-series.md): fixed-interval observations, linear trends, seasonal cycles, noise, anomalies and missing values.

[Built-in domain scenarios](scenarios.md): e-commerce, university, library, human resources, blog and inventory with related typed tables.

Extended scenarios include hotel, restaurant, customer support, online learning, logistics and cinema. See [all 12 scenarios](scenarios.md).
