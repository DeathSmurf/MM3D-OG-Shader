MM3D OG-Shader v2.1 for Project Kafei.

**Updated v2.1 build:** this replaces the initial v2.1 downloads with the corrected configuration lookup implementation. Replace any earlier v2.1 executable with this build.

## Improvements

- Greatly reduced memory use when reading large Qt configuration files.
- Fixed slow repeated lookups in configurations containing millions of short profile and directory entries. Section headers are located in byte blocks and their positions are reused until the file changes. Values are read fresh on each lookup.
- INI editing, backups and restoration use bounded buffers and temporary files while preserving unrelated bytes and user settings.
- Theme brushes are reused and completed color animations are released. The existing design and smooth transitions are preserved.
- Texture installation and existing-file checksums use streams.
- The installer remains usable while the Project Kafei launcher is open. The existing ROM-only lock remains unchanged.

## Validation

- On the affected 878,263,837-byte INI, one lookup decreased from 5,382 ms in the initial build to 358 ms on the first corrected lookup. One hundred subsequent corrected lookups took 28 ms in total.
- Local UI memory measurements were about 89–93 MiB of working set, compared with roughly 1 GiB in the v2.0 baseline on the same installation.
- Editing and restoring a synthetic 512 MiB INI increased sampled private memory by 1.29 MiB in the engine-only test.
- Regression coverage includes 2,097,152 short profile lines, cache invalidation, block-boundary headers, UTF-16 compatibility, theme transitions, 12 languages, installation and restoration of 710 textures, and preservation of user changes.

These are local measurements; lookup timings are not game or ROM startup benchmarks. Memory use and timings vary by system and workload.

## Download

Download **MM3D.OG-Shader.v2.1.zip**, extract it, and follow **Leeme-Readme.txt**. Windows x64 and .NET Framework 4.8 are required. SHA-256 checksums are included with the release assets.

Original project code is MIT-licensed. Third-party resources retain their own licenses and credits.
