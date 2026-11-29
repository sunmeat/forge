# Date and time fixtures

[Українська](uk/dates.md) · [README](../README.md)

Set `ReferenceDate` explicitly for domain-specific scenarios. Birth dates default to the interval between 75 and 18 years before that date. Age is calculated from that birth date under .NET's calendar rules. Generic dates fall in the preceding year. Created/start members and expiry/end members fall on opposite sides of the reference date. `DateTime` uses UTC midnight and `DateTimeOffset` uses zero offset. `Date(min, max)` includes both bounds.
