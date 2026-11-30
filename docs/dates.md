# Date and time fixtures

[Українська](uk/dates.md) · [README](../README.md)

Set `ReferenceDate` explicitly for domain-specific scenarios. Birth dates default to the interval between 75 and 18 years before that date. Age is calculated from that birth date under .NET's calendar rules. Generic dates fall in the preceding year. Created/start members and expiry/end members fall on opposite sides of the reference date. `DateTime` uses UTC midnight and `DateTimeOffset` uses zero offset. `Date(min, max)` includes both bounds.

`forge.FormatDate(date)` formats a `DateOnly` with the generator's locale and the .NET short-date pattern. Pass a .NET format string for another presentation, for example `forge.FormatDate(date, "D")`. Patterns and calendar ranges follow .NET globalization data on the current platform. [Locale selection](localization.md)
