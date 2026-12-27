# Edición de configuraciones grandes en 2.1

Las operaciones de Qt y ReShade ya no construyen un array ni una cadena con el INI completo. `IniEditor` examina bloques de 64 KiB y conserva hasta 4 KiB del comienzo de cada línea para identificar secciones y claves. Copia los rangos ajenos como bytes, incluidas las líneas de cientos de MiB. Las claves que edita esta herramienta son cortas; sus valores nuevos proceden de los ajustes de la herramienta.

El archivo nuevo se prepara en disco antes de tocar el destino. Se calcula su hash, se verifica la copia original y se sustituye el destino mediante un temporal en el mismo directorio. Las instantáneas `.bak` y `.after` mantienen el formato del diario existente. Las restauraciones directas copian desde la copia de seguridad; las restauraciones con combinación generan otro archivo temporal y conservan los ajustes ajenos y las claves que el usuario haya cambiado manualmente. Un fallo durante la preparación no cambia el destino; un fallo tras un commit revierte los archivos ya escritos si no han recibido cambios externos.

También se acotan la comparación del preset original y la búsqueda de `Techniques=` en presets grandes. Las transacciones fallidas se excluyen de la selección de la última operación de ajustes.

## Verificación

```powershell
.\test.ps1 -Integration -Memory
```

- Edición de un INI sintético de 64 MiB y de otro de 512 MiB, cada uno con una sola línea enorme de estado de Qt.
- Creación y escritura, copias de seguridad, restauración directa byte por byte y restauración preservando una sección añadida posteriormente.
- INI vacío o inexistente, BOM UTF-8, Unicode, claves duplicadas, mezclas de CRLF/LF y última línea sin salto. Los INI con BOM UTF-16 se rechazan antes de modificar el destino.
- Fallos inyectados durante la preparación y después de la primera sustitución, cambios concurrentes y copia de seguridad corrupta.
- Temas, colores, 220 cambios de tema, idiomas, interfaz e instalación/restauración de las 710 texturas.

En la medición local del INI de 512 MiB, la memoria privada máxima muestreada fue de **33,73 MiB**, con un aumento de **1,29 MiB** respecto al comienzo de las operaciones; la memoria administrada máxima muestreada fue de **6,77 MiB**.

El informe de la prueba de 512 MiB se conserva en [configuration-editing-results.txt](configuration-editing-results.txt). La memoria privada y la memoria administrada se muestrean cada 10 ms durante las operaciones, sin forzar GC. Se verifica un aumento de memoria privada inferior a 64 MiB y memoria administrada inferior a 64 MiB. El proceso de esta prueba ejecuta el motor sin abrir la interfaz; sus cifras absolutas no equivalen al consumo total de la aplicación con la ventana abierta.

## Límites prácticos

Los buffers no crecen con el tamaño de una línea ajena; el tiempo de lectura y el espacio de las copias en disco sí dependen del tamaño del archivo. Se necesitan archivos temporales completos y copias de seguridad en disco para conservar la sustitución y restauración seguras. Las mediciones cubren los casos descritos y no garantizan un pico absoluto idéntico en otros equipos. Las consultas de claves siguen limitadas a las líneas cortas descritas en el informe general.
