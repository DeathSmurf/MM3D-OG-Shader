# Memoria: versión 2.1

## Causa reproducida

En el equipo de desarrollo, `qt-config.ini` ocupa 435.036.530 bytes (unos 415 MiB). La versión 2.0 llama a `Read` desde cada consulta `Get`, creando cadenas con el archivo completo para buscar valores pequeños. Una sola cadena UTF-16 de ese tamaño requiere aproximadamente 830 MiB. Las consultas repetidas generan picos adicionales. El archivo del usuario no se ha modificado.

La 2.1 limitó la memoria de las consultas a bloques pequeños. El diagnóstico posterior descubrió que el archivo real contenía millones de entradas cortas duplicadas, no una línea gigante de estado de Qt. La versión 2.1 corregida localiza las secciones por bloques de bytes y reutiliza sus posiciones mientras el archivo no cambie, evitando recorrer y materializar millones de líneas en cada consulta. Dentro de la sección conserva el límite de 16.384 caracteres por línea. Conserva la búsqueda por sección, la primera coincidencia, BOM y lectura compartida. Esta ruta es para consultar claves cortas; no sirve para recuperar valores de más de 16.384 caracteres.

## Otros cambios

- Los pinceles de la paleta conservan su identidad mediante fuentes de color enlazadas. El enlace evita que las plantillas WPF los congelen. Las animaciones terminadas se retiran explícitamente; las inversiones rápidas parten del color visible.
- Los enlaces de Henriko poseen pinceles independientes para que el resaltado no altere los colores compartidos.
- La instalación obtiene las texturas individualmente en vez de conservar todos los PNG descomprimidos en un diccionario. Los hashes de archivos se calculan por streaming. Se conserva el diario de copias y restauración.

## Medición

Prueba en procesos independientes sobre la misma instalación local, ventana WPF fuera de pantalla, 120 cambios completos y 100 cambios rápidos. Las cifras son MiB de working set del proceso, no la columna exacta del Administrador de tareas. No se fuerza GC durante el arranque ni durante los cambios de tema.

| Momento | Base 2.0 | 2.1 |
| --- | ---: | ---: |
| Inicio, después de mostrar la ventana | 1.017,92 | 89,23 |
| 20 cambios | 1.031,01 | 92,34 |
| 120 cambios | 968,84 | 92,47 |
| 100 cambios rápidos adicionales | 969,00 | 92,57 |

Reducción observada de aproximadamente el 91 % al iniciar. Son mediciones locales, no una garantía de consumo en otros equipos. La prueba no reproduce exactamente los 2.612 MB de la captura del usuario ni demuestra que las animaciones expliquen ese pico.

Los CSV completos están en `docs/performance-baseline-v2.0.csv` y `docs/performance-v2.1.csv`. La fila final fuerza GC solo como diagnóstico de objetos retenidos.

## Repetir

```powershell
.\test.ps1 -Integration -Memory
```

Los informes quedan en `build/test-results`. La prueba de configuración crea una línea de 64 MiB y comprueba consultas con asignación acotada. La prueba de memoria comprueba reutilización de pinceles, retirada de animaciones y crecimiento limitado tras los cambios de tema. Las pruebas de integración requieren los recursos de Project Kafei indicados en el README y trabajan sobre copias temporales.

## Alcance

La edición, las copias de seguridad, la sustitución del archivo y las dos rutas de restauración (directa y con combinación de cambios del usuario) también trabajan ahora con archivos temporales y buffers acotados. Se conservan los bytes de las líneas ajenas, el BOM UTF-8 y los saltos de línea. El diseño y las animaciones mantienen su implementación.

Detalles, mediciones y límites: [edición de configuraciones grandes](configuration-editing.md). No se ha medido aquí el consumo máximo del instalador externo de ReShade.
