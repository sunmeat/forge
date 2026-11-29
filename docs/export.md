# Offline export

[Українська](uk/export.md) · [README](../README.md)

`ForgeExport.Save` selects `.json`, `.jsonl`, `.ndjson`, `.csv`, `.xml` or `.sql` from the file extension, or accepts an explicit `ForgeFormat`. It writes in the destination directory and replaces the file after success. `Write` accepts an existing writable stream, leaves it open and writes rows incrementally. Caller-owned streams can contain partial data when a cancellation or error occurs.

JSON is an array, and JSON Lines has one JSON value per line. CSV uses a stable column order and writes nested content as JSON. Formula-like text receives an apostrophe by default. For machine-to-machine exact text use JSON Lines or opt out explicitly. XML encodes object properties as `field` elements with a `name` attribute, arrays as `item`, and nulls with a `null` attribute. Output follows XML 1.0 text constraints. [SQL](sql-generation.md) · [Large exports](streaming.md)
