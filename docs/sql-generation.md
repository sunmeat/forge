# Offline SQL scripts

[Українська](uk/sql-generation.md) · [README](../README.md)

`ForgeFormat.Sql` writes one INSERT per row for SQLite, SQL Server, PostgreSQL or MySQL/MariaDB. `TableName` is treated as one quoted identifier. Use a prepared table with compatible column names and types. Hexadecimal text expressions preserve Unicode and quoting. Numbers use invariant JSON literals, and nested objects use serialized JSON text. PostgreSQL text values with NUL are rejected. SQL exports create scripts only. Run scripts in your own database workflow, loading the parent table before related rows. [Database scope](roadmap.md)
