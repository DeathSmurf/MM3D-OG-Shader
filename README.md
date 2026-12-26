# MM3D OG-Shader

Herramienta que facilita la instalación del mod de restauración de sombras para **The Legend of Zelda: Majora's Mask 3D**, diseñada especialmente para **Project Kafei**.

## Funciones

- Instalación y retirada de texturas con copias de seguridad.
- Configuración de ReShade y del preset `LightingTweaks.ini`.
- Interfaz en 12 idiomas con la preferencia guardada entre sesiones.
- Bloqueo de operaciones mientras Project Kafei está abierto, con el selector de idioma disponible.

## Requisitos

Windows de 64 bits, .NET Framework 4.x con WPF y PowerShell 5.1 o posterior. Para utilizar la herramienta se requiere una instalación de Project Kafei y el juego, que no están incluidos.

## Compilar

Desde PowerShell, en la carpeta del repositorio:

```powershell
.\compile.ps1
```

El ejecutable se genera en `dist\MM3D OG-Shader.exe`, con los recursos integrados. La compilación utiliza `data.zip` e incorpora las versiones actuales de `window.xaml` y `languages.txt`.

## Pruebas

```powershell
.\test.ps1
```

Para incluir las pruebas de instalación y restauración:

```powershell
.\test.ps1 -Integration
```

Las pruebas de integración requieren Project Kafei cerrado y una instalación en `Documentos\Project Kafei`, con las texturas de Henriko en `user\load\textures\0004000000125500`. Las operaciones se realizan sobre copias temporales. Los informes se guardan en `build\test-results\`.

## Créditos

- Texturas y preset: [GameBanana](https://gamebanana.com/mods/download/666038#FileInfo_1712251).
- ReShade: [versiones en Fileion](https://reshade.fileion.com/versions).

La autoría de los componentes originales se conserva. Véase [THIRD_PARTY.md](THIRD_PARTY.md).
