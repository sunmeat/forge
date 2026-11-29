# Security and fixture privacy

[Українська](uk/security.md) · [README](../README.md)

The core uses embedded locale data and public contracts. The caller chooses the model type. Runtime handles, delegates, threads, tasks and streams are rejected as generated values. `ForgeIgnore` excludes those members from generation and export. Use dedicated models for fixture construction since their public constructors, setters, getters and callbacks execute as application code.

Email and URL fixtures use reserved namespaces. CSV and HTML use context-specific escaping. SQL quotes identifiers and writes strings as byte expressions. Export destinations come from the application. Generation and export do not send telemetry or make network requests. [Data origins](data-sources.md)
