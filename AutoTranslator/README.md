# MidasDeepSeek custom endpoint archive

- Source: `AutoTranslator/MidasEndpoint.cs`.
- Existing compiled binary: `UserLibs/Translators/MidasDeepSeek.dll`.
- Original `.csproj`/build script was not found in the game folder; this is an archive of the available source and installed binary, **not a claim of a reproducible build**.

Requires a separate compatible XUnity.AutoTranslator installation. XUnity and the DragonSong translation distribution are third-party and are not bundled here.

The preserved implementation calls an external chat-completions endpoint with the configured game text and requests model `deepseek-v4-pro`. It handles Chinese text and protects non-Chinese word runs with placeholders. The URL/model remain the existing source defaults; their availability, billing and account access are not guaranteed by this repository. No API call was made while archiving.

## Private configuration

The implementation reads its credential at runtime from **`AutoTranslator/Midas.key`**. That file is intentionally ignored and **not included**. No credentials are embedded by this publication. Configure credentials privately on your own installation; never commit the key or paste it into repository issues.

To select the endpoint, merge the following into your own existing XUnity configuration; do not replace the whole config:

```ini
[Service]
Endpoint=MidasDeepSeek
```

Use `zh-CN` as the source language for this endpoint's Chinese-only filter. Activation is optional and requires user-controlled game loading plus authorized access to the external service. This archive does not activate the endpoint or alter your installed configuration.
