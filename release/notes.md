MM3D OG-Shader v2.1.1.

## Fix

- Fixed slow configuration lookups when an INI contains millions of short profile and directory entries. Section headers are located in byte blocks, and section offsets are reused until the file changes.
- Configuration values are read fresh; cached offsets are invalidated when file size or modification time changes.
- The installer remains usable while the Project Kafei launcher is open. Existing ROM-only blocking, visual design and animations are preserved.

## Validation

- A lookup against the affected 878,263,837-byte configuration took 5,382 ms in v2.1 and 358 ms on the first corrected lookup. One hundred subsequent corrected lookups took 28 ms in total on the same machine.
- Added tests for 2,097,152 short profile lines, repeated lookups, file changes, headers crossing block boundaries and UTF-16 compatibility.

These timings are local configuration-lookup measurements, not Project Kafei or ROM startup benchmarks.
