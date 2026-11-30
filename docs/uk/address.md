# Адреси

[English](../address.md) · [README](../../README.uk.md)

`ForgeGenerator.Address()` і `ForgeContext.Place()` вибирають місто, регіон та індекс з одного запису. Словники визначають порядок вигаданої вулиці, номера будинку та географічних складників. Об’єкти мають `AddressLine`, `City`, `Region`, `PostalCode` і `Country`. Метод `CountryCode()` повертає код ISO 3166-1 alpha-2 вибраної локалі. Використовуйте ці дані в тестах форм та імпорту. [Покриття локалей](data-sources.md)
