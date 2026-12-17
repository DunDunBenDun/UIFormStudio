# Third-party notices

## Ntreev PSD Parser

Source https://github.com/NtreevSoft/psd-parser

Revision `5866c373d98707d3cbe9fe0616011698b98c85a0`

Copyright (c) 2015 Ntreev Soft co., Ltd. Licensed under the MIT License. The full license is included in `Scripts/Reader/ThirdParty/Ntreev/LICENSE.md`.

The source is included under `Scripts/Reader/ThirdParty/Ntreev` with its namespace changed to `UIFormStudio.ThirdParty.Ntreev`. Local changes add bounded ZIP and prediction decoding, unsigned RLE row lengths, strict RLE validation, text EngineData parsing, nested property lookup and consistent opacity handling. The text EngineData adapter and channel decompression helpers are implemented under `Scripts/Reader`.

## Full Serializer

Source https://github.com/jacobdufault/fullserializer

Revision `dbea7d57dbab4b8494e8614ee6b27343ba263806`

Copyright (c) Jacob Dufault. Licensed under the MIT License. The full license is included in `Scripts/Reader/ThirdParty/FullSerializer/LICENSE.md`.

The JSON-only files `fsData.cs`, `fsJsonParser.cs`, `fsJsonPrinter.cs` and `fsResult.cs` are included. Their namespace is changed to `UIFormStudio.ThirdParty.FullSerializer`. Dictionary comparisons use ordinal case-sensitive keys directly, preserving the upstream default without the reflection serializer configuration.

## Existing editor code and assets

UIForm Studio is adapted from PSD2UIForm. Existing Beijing Yiqu Technology Co., Ltd. copyright notices and terms remain in the corresponding source files and assets. These MIT notices apply to the listed third-party components.
