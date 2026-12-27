MM3D OG-Shader v2.1 for Project Kafei.

## Improvements

- Greatly reduced memory use when reading large Qt configuration files, including enormous UI-state lines.
- INI editing, backups and restoration now use bounded buffers and temporary files instead of loading entire configurations into RAM. Unrelated bytes and user settings are preserved.
- Theme brushes are reused and completed color animations are released, preserving the existing design and smooth transitions.
- Texture installation streams resources and existing-file checksums use streams.
- Failed transactions roll back committed changes where safe; concurrent user edits and corrupted backups are checked before restoration.

## Validation

- Local UI measurements: about 89–93 MiB of working set, compared with roughly 1 GiB in the v2.0 baseline on the same installation.
- Editing and restoring a synthetic 512 MiB INI: 1.29 MiB increase in sampled private memory and 6.77 MiB peak sampled managed memory in the engine-only test, without opening the UI.
- Passed regression tests for 220 theme switches, 12 languages, installation and restoration of 710 textures, large configurations, partial failures and preservation of user changes.

These are local measurements; memory use varies by system and workload.

## Download

Download **MM3D.OG-Shader.v2.1.zip**, extract it, and follow **Leeme-Readme.txt**. Windows x64 and .NET Framework 4.8 are required. SHA-256 checksums are included with the release assets.

Original project code is MIT-licensed. Third-party resources retain their own licenses and credits.
