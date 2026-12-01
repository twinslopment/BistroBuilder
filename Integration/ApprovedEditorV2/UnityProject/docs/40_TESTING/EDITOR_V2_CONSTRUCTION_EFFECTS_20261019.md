# Editor V2 — aceptación de efectos A, C, E, I, K, T — 19/10/2026

## Build y recorrido real

Windows Unity 6000.3.19f1, pantalla completa sin bordes a 1920 × 1080. Build `Builds/Windows/EditorV2_ConstructionEffects_20261019/BistroBuilder_EditorV2.exe`, compilación correcta, cero errores y doce advertencias anteriores. Se mantiene la advertencia de script ausente en GameSystems. La prueba nativa utiliza una ventana visible de BistroBuilder y entrada real de InputSystem y EventSystem.

Resultado del recorrido nuevo: **124 comprobaciones PASS**, sin Error, Exception o Assert inesperados. Para cada letra se verifica el raycast del selector, el arrastre de un muro y de una habitación, la publicación inmediata de un único cambio en el historial, la animación de los Renderer correspondientes, su restauración, la ausencia de cargos antes de Aplicar y Deshacer. También se comprueban las demos, la cancelación de un gesto, cambiar de variante, entrar en Superficies, el interruptor y desactivar el presentador. Los conjuntos visuales no contienen colliders.

El recorrido C deshace una habitación mientras está descendiendo el ensamblaje: la animación termina, sus Renderer se restauran y Rehacer recupera la habitación mediante la autoridad existente. Las capturas nativas documentan guía y transformación para las seis variantes; se inspeccionan como imágenes reales del ejecutable.

Regresión del taller anterior en esta misma build: **370 comprobaciones PASS**. Incluye la comparación contra el arte A aprobado, las seis herramientas, entrada de ratón, parámetros, veinte acabados, Aplicar/Descartar, cargo exacto de Finance, Undo/Redo, Save/Load y límites del panel a 1920 × 1080 y 1280 × 720.

La primera ejecución de desarrollo registró un fallo en la espera del test de la demo A: comprobaba su limpieza antes de que terminase la pausa final de 0,7 segundos. Se corrigió la espera del verificador y se repitió todo el recorrido; no se eliminó ni se acortó la pausa para obtener PASS. La evidencia de ese primer intento se conserva en Logs/ConstructionEffects20261019/first-native-run.

## Rendimiento y límites de la medición

Durante los doce gestos de confirmación se recogieron 599 intervalos de fotograma: mediana 33,333 ms, P95 33,351 ms, máximo 83,333 ms, Intel Iris Xe. Este recorrido funcional conserva las preferencias de presentación y no fuerza al final de la carga inicial una configuración de 60 FPS. Estos intervalos no se presentan como comparación controlada con la medición anterior de 60 FPS ni como garantía de rendimiento constante. Los conjuntos visuales están precargados y comparten mallas/materiales.

La prueba general de fluidez, sus resultados y sus condiciones se conservan por separado en la carpeta de evidencia. Mide cámara, superficies y selección de mobiliario; no debe confundirse con el muestreo de los seis efectos activos.

## Evidencia y conservación

Informes y doce capturas: `docs/40_TESTING/evidence/construction-effects-20261019/`. El manifiesto registra hashes de código, build y datos canónicos. `Prototype_Restaurant.unity`, las tarifas y SurfaceLibrary mantienen los hashes de la revisión anterior. El índice Git real no se modifica para regenerar el bundle documental.

Se entrega una revisión visual con seis alternativas, no el cierre global de todos los sistemas del juego. La aprobación estética final de cada variante corresponde a la prueba del creador.

## Contraste de fluidez general

La primera carga de 1.000 fotogramas completó el recorrido sin errores, pero registró tiempos mayores que la referencia anterior. Se conserva íntegra; no se utiliza como evidencia de una mejora. Se volvió a ejecutar la misma carga en la build A anterior y, a continuación, en la nueva build con el presentador de efectos habilitado. No hubo compilación de Unity simultánea con las pruebas. Son muestras secuenciales del equipo, no una prueba estadística que aísle temperatura, carga del sistema u otras condiciones.

| Carga | A anterior, mediana ms | Nueva, mediana ms | Nueva, P95 ms |
|---|---:|---:|---:|
| Superficies en reposo | 17,118 | 16,733 | 25,607 |
| Zoom de cámara | 23,200 | 19,280 | 29,847 |
| Cambios de acabado | 17,627 | 16,832 | 28,102 |
| Selección de mobiliario | 18,955 | 16,939 | 33,236 |
| Zoom de fotografía | 16,733 | 16,896 | 30,817 |

La repetición nueva finaliza PASS, cero errores, 15 MeshFilters con LOD nativo y umbral 1, i7-1355U / Iris Xe, 1920 × 1080. En esta repetición no se reproduce el aumento general de tiempos de la primera muestra. Se conserva también el máximo por fase en los informes; no se afirma que no existan picos ni que los seis efectos activos funcionen siempre a 60 FPS.