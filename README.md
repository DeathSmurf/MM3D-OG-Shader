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
- Interface in 12 languages, with your preference saved between sessions.
- Installation controls locked while Project Kafei is running, with the language selector still available.

## Interface

![MM3D OG-Shader main window](docs/images/interfaz.png)

| Language selection | Installer locked while Project Kafei is running |
| --- | --- |
| ![Language selector with 12 available languages](docs/images/idiomas.png) | ![Installer lock message](docs/images/bloqueo.png) |

## Requirements

64-bit Windows and .NET Framework 4.8 with WPF. Building requires PowerShell 5.1 or later. Using the tool requires an installation of Project Kafei and the game, neither of which is included.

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

Integration tests require Project Kafei to be closed and installed in `Documents\Project Kafei`, with Henriko textures in `user\load\textures\0004000000125500`. Operations run on temporary copies. Reports are saved in `build\test-results\`.

## License

The original installer code, scripts, interface, translations, and documentation are available under the [MIT License](LICENSE). You may use, fork, modify, and redistribute them, including commercially, without asking permission, provided you retain the copyright and license notices.

Bundled textures, the preset, ReShade, and third-party artwork retain their own terms. The source mod lists CC BY-NC-ND 4.0; credit alone does not remove its noncommercial and no-derivatives restrictions. See [third-party notices](THIRD_PARTY.en.md).

## Credits

- Textures and preset: [GameBanana](https://gamebanana.com/mods/download/666038#FileInfo_1712251).
- ReShade 6.9.1 Addon: [official website](https://reshade.me/) · [versions on Fileion](https://reshade.fileion.com/versions).

Credit for the original components is preserved. See [THIRD_PARTY.en.md](THIRD_PARTY.en.md).
