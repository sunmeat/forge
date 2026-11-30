# Addresses

[Українська](uk/address.md) · [README](../README.md)

`ForgeGenerator.Address()` and `ForgeContext.Place()` use a single city, region and postal-code tuple. Catalogs specify local ordering for the fictional street, number and any locality components. Address objects have `AddressLine`, `City`, `Region`, `PostalCode` and `Country`. Use `CountryCode()` for the locale's ISO 3166-1 alpha-2 code. Use these fixtures for form and import tests. [Locale coverage](data-sources.md)
