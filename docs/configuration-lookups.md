# Versión 2.1 corregida: consultas lentas

El archivo afectado tenía 878.263.837 bytes y 15.467.227 líneas. Contenía 196.608 perfiles de entrada, 131.072 mapas táctiles y 262.144 entradas de directorios de juegos, con muchas copias idénticas. Las pruebas de la compilación inicial de la 2.1 usaron una sola línea enorme; no representaban este caso real.

La compilación inicial de la 2.1 recorría y convertía cada línea anterior a `[Utility]` al consultar `custom_textures`. La activación de la ventana vuelve a consultar el estado y podía repetir ese trabajo en el hilo de la interfaz.

La corrección busca encabezados de sección en bloques binarios sin crear cadenas para las entradas ajenas. Conserva posiciones de sección para un máximo de 64 consultas de archivo/sección, con invalidación por tamaño y fecha de modificación. Los valores se leen de nuevo en cada consulta. El diseño, las animaciones y el uso con el launcher abierto conservan su comportamiento anterior; el bloqueo continúa limitado a la ROM.

## Medición de una consulta

| Caso | Tiempo local |
| --- | ---: |
| 2.1 inicial, archivo afectado | 5.382 ms |
| 2.1 corregida, primera consulta al mismo archivo | 358 ms |
| 2.1 corregida, 100 consultas posteriores al mismo archivo | 28 ms en total |

Estas cifras corresponden a la función de consulta, no al arranque del juego. La comparación con una instalación limpia confirmó que el ejecutable de Project Kafei y las tres bibliotecas Qt comparadas tenían los mismos SHA-256. No se ha demostrado que MM3D OG-Shader generase las entradas duplicadas ni que hubiese escrituras simultáneas.

Se añadió una prueba con 2.097.152 líneas cortas, además de los casos de línea enorme, cambios de archivo, BOM, UTF-16 y encabezados que cruzan un bloque. Para repetir: `./test.ps1`.

El usuario confirmó que Project Kafei volvió a abrir rápido después de la reparación de su configuración. Las mediciones de esta página corresponden a la consulta de OG-Shader. La versión corregida se publica como 2.1, sustituyendo los adjuntos iniciales.
