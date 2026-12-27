<p align="center">
  <img src="docs/images/logo.png" alt="MM3D OG-Shader logo" width="240">
</p>

# MM3D OG-Shader

**English** | [Español](README.es.md)

A tool that simplifies installing the shadow restoration mod for **The Legend of Zelda: Majora's Mask 3D**, designed specifically for **Project Kafei**. It brings texture installation and ReShade configuration together in one interface.

## Download

Download the ZIP from the [latest release](https://github.com/DeathSmurf/MM3D-OG-Shader/releases/latest), extract its contents, and follow the English instructions in `Leeme-Readme.txt`.

## Features

- Texture installation and removal with backups.
- ReShade and `LightingTweaks.ini` preset configuration.
- Install/remove button for `LightingTweaks.ini`, with backups and preservation of unrelated ReShade settings.
- Henriko textures are optional. Their row includes the “Optional textures” subtitle and links to the creator's Patreon and texture-pack website.
- Borderless Henriko icons adapt to the theme, with a soft amber highlight on hover.
- Light and dark themes follow Windows, with smooth transitions and a sun/moon button for manual switching. Both keep the amber accent.
- The header initially shows a moon in dark mode and a sun in light mode. Each hover alternates the icon with an upward reel animation and keeps it when the pointer leaves; clicking changes the theme.
- Missing Henriko textures are marked with an orange minus and “Optional”; detected textures keep the green check.
- Yellow rebuild button with a black symbol, a press animation, and a fading “Rebuild preset” tooltip. The replaced preset is backed up.
- Consistent dark tooltips with an amber border and a smooth fade-in throughout the interface.
- Interface in 12 languages, with smooth text transitions and your preference saved between sessions.
- Installation controls lock only while a ROM is running; the launcher can remain open. Closing the ROM unlocks the installer automatically.
- Smooth blur and fade transitions, with the language selector still available during the lock.
- Verification circles become gray and empty during the ROM lock, then recover their verification symbols and colors when it ends.
- Verification survives returning to the launcher and recovers automatically when files are temporarily busy.
- Footer label: “Tested on Project Kafei v1.2.0”.

The `LightingTweaks.ini` indicator reflects the file itself, independently of its selection in ReShade:

| Indicator | File status |
| --- | --- |
| Green ✓ | Matches the original preset. |
| Orange ✓ | Exists but differs from the original. |
| Red × | File not found. |

## Interface

![MM3D OG-Shader main window](docs/images/interfaz.png)

| Language selection | Installer locked while Project Kafei is running |
| --- | --- |
| ![Language selector with 12 available languages](docs/images/idiomas.png) | ![Installer lock message](docs/images/bloqueo.png) |

## Requirements

64-bit Windows and .NET Framework 4.8 with WPF. Building requires PowerShell 5.1 or later. Using the tool requires an installation of Project Kafei and the game, neither of which is included.

## Version 2.1: memory and lookups

INI lookups use bounded buffers, theme brushes are reused and completed color animations are detached. Texture installation loads one resource at a time and file checksums use streams. Large INI edits, backups and restores also use bounded buffers and preserve unrelated settings.

The corrected 2.1 build avoids scanning millions of unrelated profile entries on every lookup while preserving use with the launcher open. See the [hotfix details](docs/configuration-lookups.md).

See the [performance report](docs/performance.md) for measurements and scope. Include memory regression checks with `./test.ps1 -Integration -Memory`.

## Build

Run the following in PowerShell from the repository folder:

```powershell
.\compile.ps1
```

The executable is generated at `dist\MM3D OG-Shader.exe`, with resources embedded. The build uses `data.zip` and includes the current versions of `window.xaml` and `languages.txt`.

To create the distribution ZIP, run `.\package.ps1`.

## Tests

```powershell
.\test.ps1
```

To include installation and restoration tests:

```powershell
.\test.ps1 -Integration
```

Integration tests require the ROM to be closed and Project Kafei to be installed in `Documents\Project Kafei`, with Henriko textures in `user\load\textures\0004000000125500`. They check preset reset, launcher/game detection, animated transitions, and file restoration using temporary copies. Reports are saved in `build\test-results\`.

## Forking, redistribution, and license

**You may fork, modify, and redistribute the project's original code without asking permission**, including commercially. Credit **DeathSmurf** by retaining the copyright notice and the [MIT License](LICENSE). This license also covers the original scripts, interface, translations, and documentation.

**Textures and other third-party resources retain their own licenses.** If your fork or distribution includes textures, the preset, ReShade, or third-party artwork, you must respect their licenses and preserve their authors' credits and notices. The source mod lists CC BY-NC-ND 4.0; attribution alone does not remove its noncommercial and no-derivatives restrictions. See [third-party notices](THIRD_PARTY.en.md).

## Credits

- Textures and preset: [GameBanana](https://gamebanana.com/mods/download/666038#FileInfo_1712251).
- ReShade 6.9.1 Addon: [official website](https://reshade.me/) · [versions on Fileion](https://reshade.fileion.com/versions).
- Optional Henriko textures: [website](https://www.henrikomagnifico.com/texture-packs) · [Patreon](https://www.patreon.com/cw/henrikomagnifico). The pack is not bundled.

Credit for the original components is preserved. See [THIRD_PARTY.en.md](THIRD_PARTY.en.md).
