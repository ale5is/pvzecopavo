# Comparación de rendimiento: escena original vs escenas separadas

Fecha: 2026-12-23
Proyecto: `ale5is/pvzecopavo`
Unity: `2022.3.62f3`
Equipo: Ryzen 5 5600G (6C/12T), Radeon integrada, 16 GB RAM, Windows 10 IoT Enterprise LTSC, Direct3D 11.
Resolución: 1920×1080, pantalla completa.

## Versiones comparadas

- Original monolítica: `d91c07d701e99bff48bb4a9663ac7ba235169169` (2026-12-13), `level0.unity` monolítica.
- Actual: `fdf038a2bcdd2c1213a42a978d9a53d8d9b14ff0`, con división en escenas aditivas. El build actual también incluye los cambios locales sin commit existentes en el momento de la prueba.

## Protocolo

- Mismo equipo, Unity, API gráfica D3D11, resolución y modo de pantalla.
- Tres ejecuciones por versión.
- Menú principal en reposo; 10 s de calentamiento y 30 s de captura por ejecución.
- Para FPS, frame time, Main Thread, GPU Frame Time, GC Alloc y memoria Unity se usó `ProfilerRecorder` en Development Builds idénticos en opciones.
- Para Working Set, Private Bytes, CPU del proceso, uso del motor GPU 3D y tiempo hasta crear la ventana se hicieron tres pasadas adicionales con builds no-Development.
- Los archivos CSV adjuntos contienen las muestras originales sin resumir.

## Resultados del ProfilerRecorder (media de tres pasadas)

| Métrica | Original | Actual | Cambio |
|---|---:|---:|---:|
| FPS promedio | 59.80 | 60.30 | +0.84% |
| 1% low FPS | 58.61 | 58.56 | -0.08% |
| Frame time promedio | 16.725 ms | 16.753 ms | +0.17% |
| Main Thread promedio | 16.715 ms | 16.742 ms | +0.16% |
| GPU Frame Time promedio | 1.517 ms | 1.988 ms | +31.03% |
| GC Alloc promedio | 682.8 B/frame | 683.0 B/frame | +0.04% |
| GC Alloc máximo observado | 684 B/frame | 686 B/frame | +2 B |
| Total Used Memory de Unity | 910.17 MB | 910.27 MB | +0.01% |

El marcador `Render Thread` no estuvo disponible en estas ejecuciones (`-1`), por lo que no se informa un valor inventado.

## Resultados externos del proceso (media de tres pasadas)

| Métrica | Original | Actual | Cambio |
|---|---:|---:|---:|
| Working Set promedio | 851.5 MB | 842.4 MB | -1.1% |
| Private Bytes promedio | 1205.5 MB | 1190.2 MB | -1.3% |
| CPU promedio del proceso | 2.22% | 2.35% | +5.5% |
| Uso promedio del motor GPU 3D | 10.27% | 15.87% | +54.5% |
| Tiempo hasta que aparece la ventana | 0.66 s | 0.88 s | +34.0% |

El tiempo de ventana mide la creación de la ventana principal, no el instante exacto en que todos los sistemas del juego terminan de cargar.

## Interpretación

1. **RAM:** prácticamente igual; la división de escenas no produjo una reducción medible en este escenario.
2. **GC:** prácticamente idéntico; no hay mejora de asignaciones por frame.
3. **CPU/FPS:** prácticamente iguales. Ambos builds se mantuvieron cerca del límite de 60 FPS, así que esto no demuestra una mejora de rendimiento máximo.
4. **GPU:** el marcador GPU Frame Time subió aproximadamente 31% y el contador externo de uso 3D subió aproximadamente 54%. Es una regresión a investigar, aunque el FPS permaneció limitado cerca de 60.
5. **Carga inicial:** la ventana apareció algo más tarde en la versión actual; todavía falta medir el evento real de “partida lista”.

## Límites y conclusión

Esta es una medición reproducible del **menú principal en reposo**, no de una partida completa. La versión actual carga las escenas aditivas requeridas por el bootstrap, incluidas `GameplayUI`, `FrontendCatalog` y `Multiplayer`; no existe todavía carga selectiva efectiva para evitar cargar módulos que no se usan. Por eso la separación actual es principalmente una mejora de organización y propiedad, no una optimización de memoria demostrada.

Además, el baseline y el actual difieren en muchas modificaciones de código, no solo en la escena. El resultado compara las dos versiones completas, pero no permite atribuir toda diferencia exclusivamente a la división de escenas. Para cerrar esa atribución falta una pasada en un nivel de juego con recorrido reproducible y medir el tiempo exacto hasta `IsReady`/partida lista.

**Conclusión provisional:** no hay evidencia de mejora de RAM, GC, CPU o FPS en el menú; la GPU trabaja más en la versión actual. La separación arquitectónica todavía no se traduce en una mejora de rendimiento y conviene priorizar carga selectiva de escenas y perfilar `GameplayUI`.
