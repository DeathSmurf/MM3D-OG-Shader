<p align="center">
  <img src="docs/images/logo.png" alt="Logo de MM3D OG-Shader" width="240">
</p>

# MM3D OG-Shader

[English](README.md) | **Español**

Herramienta que facilita la instalación del mod de restauración de sombras para **The Legend of Zelda: Majora's Mask 3D**, diseñada especialmente para **Project Kafei**. Reúne la instalación de texturas y la configuración de ReShade en una misma interfaz.

## Descargar

Descarga el ZIP de la [última versión](https://github.com/DeathSmurf/MM3D-OG-Shader/releases/latest), extrae su contenido y sigue `Leeme-Readme.txt`.

## Funciones

- Instalación y retirada de texturas con copias de seguridad.
- Configuración de ReShade y del preset `LightingTweaks.ini`.
- Botón «Instalar/Quitar» para `LightingTweaks.ini`, con copias de seguridad y conservación de los demás ajustes de ReShade.
- Las texturas de Henriko son opcionales. Su fila incluye el subtítulo «Texturas opcionales» y enlaces al Patreon del autor y a su web de texturas.
- Los iconos de Henriko se adaptan al tema, sin marcos y con iluminación anaranjada suave al pasar el mouse.
- Temas claro y oscuro según Windows, con transiciones suaves y un botón de sol/luna para alternar manualmente. Ambos conservan el acento anaranjado.
- La cabecera empieza con luna en oscuro y sol en claro. Cada entrada del mouse alterna el icono con un carrete ascendente y lo conserva al retirar el puntero; el tema cambia al hacer clic.
- Si no están presentes, se muestra un círculo naranja con un signo menos y «Opcional»; si se detectan, conservan la verificación verde.
- Botón amarillo de reconstrucción con símbolo negro, animación de presión y texto emergente suave «Reconstruir preset». Guarda una copia del preset sustituido.
- Textos emergentes oscuros, con borde amarillo y aparición suave, en toda la interfaz.
- Interfaz en 12 idiomas con transiciones suaves y la preferencia guardada entre sesiones.
- Bloqueo de operaciones solo mientras se ejecuta una ROM; el launcher puede permanecer abierto. Al cerrar la ROM, el instalador se desbloquea automáticamente.
- Transiciones suaves de desenfoque y opacidad, con el selector de idioma disponible durante el bloqueo.
- Los círculos de verificación quedan grises y vacíos durante el bloqueo por la ROM y recuperan sus símbolos y colores al desbloquearse.
- La verificación se conserva al volver al launcher y se recupera automáticamente si un archivo está ocupado temporalmente.
- Indicación en el pie: «Probado en Project Kafei v1.2.0».

El indicador de `LightingTweaks.ini` refleja el archivo, independientemente de su selección en ReShade:

| Indicador | Estado del archivo |
| --- | --- |
| Verde ✓ | Coincide con el preset original. |
| Naranja ✓ | Existe, pero es diferente del original. |
| Rojo × | No se encuentra el archivo. |

## Interfaz

![Ventana principal de MM3D OG-Shader](docs/images/interfaz.png)

| Selección de idioma | Bloqueo con Project Kafei abierto |
| --- | --- |
| ![Selector con los 12 idiomas disponibles](docs/images/idiomas.png) | ![Aviso de bloqueo del instalador](docs/images/bloqueo.png) |

## Requisitos

Windows de 64 bits y .NET Framework 4.8 con WPF. La compilación requiere PowerShell 5.1 o posterior. Para utilizar la herramienta se requiere una instalación de Project Kafei y el juego, que no están incluidos.

## Versión 2.1: memoria y consultas

Las consultas INI leen bloques de 8 KiB y descartan líneas ajenas demasiado grandes. Los pinceles del tema se reutilizan y sus animaciones se retiran al terminar. Las texturas se cargan individualmente durante la instalación y las comprobaciones de archivos calculan sus hashes por streaming. La edición, las copias de seguridad y la restauración de INI grandes también trabajan por bloques y preservan los ajustes ajenos.

La versión 2.1 corregida evita recorrer millones de entradas ajenas en cada consulta, conservando el uso con el launcher abierto. [Detalles de la corrección](docs/configuration-lookups.md).

Mediciones y límites: [informe de rendimiento](docs/performance.md). Para ejecutar también las pruebas de memoria: `./test.ps1 -Integration -Memory`.

## Compilar

Desde PowerShell, en la carpeta del repositorio:

```powershell
.\compile.ps1
```

El ejecutable se genera en `dist\MM3D OG-Shader.exe`, con los recursos integrados. La compilación utiliza `data.zip` e incorpora las versiones actuales de `window.xaml` y `languages.txt`.

Para generar el ZIP de distribución: `.\package.ps1`.

## Pruebas

```powershell
.\test.ps1
```

Para incluir las pruebas de instalación y restauración:

```powershell
.\test.ps1 -Integration
```

Las pruebas de integración requieren la ROM cerrada y una instalación de Project Kafei en `Documentos\Project Kafei`, con las texturas de Henriko en `user\load\textures\0004000000125500`. Comprueban el restablecimiento del preset, la detección del launcher y del juego, las transiciones animadas y la restauración de archivos sobre copias temporales. Los informes se guardan en `build\test-results\`.

## Bifurcaciones, redistribución y licencia

**Puedes bifurcar, modificar y redistribuir el código original del proyecto sin pedir permiso**, incluso comercialmente. Da crédito a **DeathSmurf** conservando el aviso de autoría y la [licencia MIT](LICENSE). Esta licencia también cubre los scripts, la interfaz, las traducciones y la documentación originales.

**Las texturas y los demás recursos de terceros conservan sus propias licencias.** Si tu bifurcación o distribución incluye texturas, el preset, ReShade o elementos gráficos ajenos, debes respetar sus licencias y conservar los créditos y avisos de sus autores. El mod de origen indica CC BY-NC-ND 4.0; dar crédito no elimina sus restricciones de uso comercial y distribución de modificaciones. Consulta los [avisos de terceros](THIRD_PARTY.md).

## Créditos

- Texturas y preset: [GameBanana](https://gamebanana.com/mods/download/666038#FileInfo_1712251).
- ReShade 6.9.1 Addon: [sitio oficial](https://reshade.me/) · [versiones en Fileion](https://reshade.fileion.com/versions).
- Texturas opcionales de Henriko: [página web](https://www.henrikomagnifico.com/texture-packs) · [Patreon](https://www.patreon.com/cw/henrikomagnifico). El paquete no está incluido.

La autoría de los componentes originales se conserva. Véase [THIRD_PARTY.md](THIRD_PARTY.md).
