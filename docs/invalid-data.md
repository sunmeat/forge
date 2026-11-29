# Invalid fixture values

[Українська](uk/invalid-data.md) · [README](../README.md)

`InvalidEmails` produces syntactically invalid examples. `InvalidDates` returns the nearest representable values outside inclusive bounds. `OutsideInt32` returns an oversized numeric string. `OversizedText` exceeds a specified length by one character. These operations return explicit negative cases for tests and are separate from normal profile generation.
