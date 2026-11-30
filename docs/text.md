# Localized text

[Українська](uk/text.md) · [README](../README.md)

`Word` and `Words(count)` sample the selected vocabulary. `Sentence` and `Sentences(count)` use the selected sentence catalog. `Paragraph` joins four sentences, and `Paragraphs(count)` separates paragraphs with a blank line. Chinese and Japanese use no extra space between entries. `Forge.LoremIpsum()` returns a fixed Latin placeholder.

`Text(length)` and `Text(minLength, maxLength)` measure length in Unicode text elements using .NET string segmentation. Bounds are inclusive. The generator can truncate the final sentence at a text element boundary. Text is capped at 100,000 elements, collections at 10,000 words or sentences, and paragraphs at 2,500. A zero count or length returns an empty string.

`ForgeContext` exposes the same localized operations for fluent rules. The automatic `Description`, `Bio`, `Message` and `Text` conventions still sample one sentence. `ForgeFixtures.Text()` supplies boundary values for normalization and rendering tests. [Catalog coverage](data-sources.md) · [Export security](security.md)
