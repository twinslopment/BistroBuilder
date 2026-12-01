# Revisión cinematográfica de construcción — 19/10/2026

## Estado de entrega

Motor reutilizable conectado a los gestos reales de Pared/Habitación, build de revisión 6. **IMPLEMENTADO** y comprobaciones técnicas ejecutadas **PASS**. Los doce casos continúan **PENDIENTE DE REVISIÓN VISUAL**; ninguno está aprobado artísticamente. No se afirma una reproducción idéntica ni se integra en la rama principal. El objetivo de 60 FPS no se cumple en el equipo medido.

Rama `codex/construction-cinematics-v1-20261019`. Worktree `C:/Users/mruperez/.codex/worktrees/editor-v2-galeria-fiel/BistroBuilder`. La rama principal conserva `3b279d717dac843dfb3294c2efa37afebc7d95d9`. El commit de revisión se comunica junto a la entrega; no se realiza merge.

La build se valida sobre el estado previo de Editor V2 existente en este worktree, que ya contenía cambios sin commit. El commit de efectos excluye esos cambios de implementación ajenos. No se ha validado que este commit aislado compile desde un checkout limpio sin ese trabajo previo; el manifiesto identifica las fuentes y el ensamblado de la build efectivamente probada.

## Pruebas ejecutadas

- Unity 6000.3.19f1 / URP Forward+: build Windows correcta, cero errores y doce advertencias anteriores, registradas en el log. Se conserva el aviso de script ausente en GameSystems.
- Recorrido funcional final: **124 comprobaciones PASS**. Selección por raycast nativo, arrastre real de las seis variantes en dos tipologías, historial inmediato, restauración de Renderer, ausencia de cargos extra, interrupción de C con Undo/Redo, cancelación, cambio de modo, interruptor y desactivación.
- Regresión del taller: **370 comprobaciones PASS en revisión 5**, cuyo taller no cambia en revisión 6. Miniaturas A originales, seis herramientas, medidas, veinte acabados, Aplicar/Descartar, Finance exacto, historial, serialización/carga y panel a 1920 × 1080 y 1280 × 720. La comparación de píxeles original se adjunta.
- Seis procesos de captura final, cada uno con **176 comprobaciones PASS**: repiten el mismo conjunto común de 36 combinaciones de perfil/tamaño/orientación, texturas y propiedades físicas heredadas, estados habilitados/deshabilitados de Renderer, estabilidad de pools, 80 interrupciones y límites del pliegue. Cada proceso añade sus dos construcciones canónicas y sus mediciones; son comprobaciones repetidas, no 1.056 escenarios distintos.
- Doce secuencias completas y contiguas: 24 MP4 individuales, uno normal y otro lento por caso, más un montaje. 36 capturas de fase a 1080p y doce inspecciones a 3840 × 2160, todas renderizadas por Unity.

Los primeros intentos interrumpidos no se aceptaron ni mezclaron. Una prueba antigua esperaba la duración fija de V1 en vez de la configuración muro/habitación; se corrigió el verificador. El verificador del taller también coincidía con un segundo arranque opcional de preview en el fotograma 150; se retiró ese arranque de su invocación. Ambos fallos se conservaron en Logs y se repitieron las pruebas. Los procesos supervisados finales terminaron con código cero.

## Matriz de doce casos

[Revisión de los doce vídeos](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/REVISAR_EFECTOS.html) · [Montaje nativo](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/videos/SEIS_EFECTOS_DOCE_CASOS.mp4).

| Caso | Implementación / técnica | Evidencia real | Observación | Aprobación visual |
|---|---|---|---|---|
| A · muro | IMPLEMENTADO / PASS | r5 · [Normal](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/videos/A_muro_normal.mp4) · [Lento](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/videos/A_muro_lento.mp4) · [4K](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/A_muro_2_transformar_4K.png) | Recorrido direccional y entrega al enlucido real; halo contenido. | PENDIENTE DE REVISIÓN VISUAL |
| A · habitacion | IMPLEMENTADO / PASS | r5 · [Normal](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/videos/A_habitacion_normal.mp4) · [Lento](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/videos/A_habitacion_lento.mp4) · [4K](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/A_habitacion_2_transformar_4K.png) | Recorrido direccional y entrega al enlucido real; halo contenido. | PENDIENTE DE REVISIÓN VISUAL |
| C · muro | IMPLEMENTADO / PASS | r5 · [Normal](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/videos/C_muro_normal.mp4) · [Lento](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/videos/C_muro_lento.mp4) · [4K](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/C_muro_2_transformar_4K.png) | Paneles rígidos, separación de esquina y asentamiento sutil de 12,5 cm. | PENDIENTE DE REVISIÓN VISUAL |
| C · habitacion | IMPLEMENTADO / PASS | r5 · [Normal](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/videos/C_habitacion_normal.mp4) · [Lento](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/videos/C_habitacion_lento.mp4) · [4K](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/C_habitacion_2_transformar_4K.png) | Paneles rígidos, separación de esquina y asentamiento sutil de 12,5 cm. | PENDIENTE DE REVISIÓN VISUAL |
| E · muro | IMPLEMENTADO / PASS | r6 · [Normal](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/videos/E_muro_normal.mp4) · [Lento](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/videos/E_muro_lento.mp4) · [4K](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/E_muro_2_transformar_4K.png) | Guía neutra y superficie provisional en planta; bisagras reales; el ángulo se reduce ante obstáculos y puede quedar vertical en contacto. | PENDIENTE DE REVISIÓN VISUAL |
| E · habitacion | IMPLEMENTADO / PASS | r6 · [Normal](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/videos/E_habitacion_normal.mp4) · [Lento](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/videos/E_habitacion_lento.mp4) · [4K](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/E_habitacion_2_transformar_4K.png) | Guía neutra y superficie provisional en planta; bisagras reales; el ángulo se reduce ante obstáculos y puede quedar vertical en contacto. | PENDIENTE DE REVISIÓN VISUAL |
| I · muro | IMPLEMENTADO / PASS | r5 · [Normal](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/videos/I_muro_normal.mp4) · [Lento](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/videos/I_muro_lento.mp4) · [4K](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/I_muro_2_transformar_4K.png) | Doce estratos volumétricos; las juntas temporales se fusionan. | PENDIENTE DE REVISIÓN VISUAL |
| I · habitacion | IMPLEMENTADO / PASS | r5 · [Normal](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/videos/I_habitacion_normal.mp4) · [Lento](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/videos/I_habitacion_lento.mp4) · [4K](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/I_habitacion_2_transformar_4K.png) | Doce estratos volumétricos; las juntas temporales se fusionan. | PENDIENTE DE REVISIÓN VISUAL |
| K · muro | IMPLEMENTADO / PASS | r5 · [Normal](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/videos/K_muro_normal.mp4) · [Lento](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/videos/K_muro_lento.mp4) · [4K](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/K_muro_2_transformar_4K.png) | Frente dentado volumétrico; guía sólo delante de la costura, sin superficie coplanar. | PENDIENTE DE REVISIÓN VISUAL |
| K · habitacion | IMPLEMENTADO / PASS | r5 · [Normal](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/videos/K_habitacion_normal.mp4) · [Lento](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/videos/K_habitacion_lento.mp4) · [4K](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/K_habitacion_2_transformar_4K.png) | Frente dentado volumétrico; guía sólo delante de la costura, sin superficie coplanar. | PENDIENTE DE REVISIÓN VISUAL |
| T · muro | IMPLEMENTADO / PASS | r5 · [Normal](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/videos/T_muro_normal.mp4) · [Lento](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/videos/T_muro_lento.mp4) · [4K](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/T_muro_2_transformar_4K.png) | Molde esmerilado, cierres de latón y dos frentes orgánicos cerrados; mayor coste de CPU. | PENDIENTE DE REVISIÓN VISUAL |
| T · habitacion | IMPLEMENTADO / PASS | r5 · [Normal](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/videos/T_habitacion_normal.mp4) · [Lento](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/videos/T_habitacion_lento.mp4) · [4K](../../Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery/T_habitacion_2_transformar_4K.png) | Molde esmerilado, cierres de latón y dos frentes orgánicos cerrados; mayor coste de CPU. | PENDIENTE DE REVISIÓN VISUAL |

## Condiciones y rendimiento medido

Intel Core i7-1355U, Intel Iris Xe, 16.068 MB de RAM, Windows, 1920 × 1080. Plan de energía Equilibrado; lectura de batería del ensayo: 60 %, BatteryStatus=1. No se cambió la energía del equipo. Escena real con mobiliario, sombras y paneles, cámara de comparación 158°/40°, luz de revisión 45°/158°/0° restaurada al terminar. Las referencias artísticas usan otra composición e iluminación: los vídeos permiten valorar el efecto en el proyecto real.

Cada caso usa exactamente las poses, altura, espesor y Renderer recién confirmados para Baseline, Optimized y Ultra. Quince fotogramas de preparación y 120 muestras por perfil; sin capturas, codificación ni escritura de CSV dentro del bucle muestreado. Baseline muestra la proyección canónica sin el efecto. Los perfiles se miden consecutivamente en un portátil de uso general: variaciones entre tramos no demuestran por sí solas una aceleración ni un coste GPU causal exacto.

| Caso | Base ms mediana | Optimizada ms mediana | Ultra ms mediana | CPU propia Ultra mediana / P95 ms | GC propio máximo B |
|---|---:|---:|---:|---:|---:|
| A_muro | 66.14 | 74.83 | 76.36 | 0.233 / 0.421 | 0 |
| A_habitacion | 64.69 | 59.44 | 61.69 | 0.426 / 0.733 | 0 |
| C_muro | 63.71 | 63.06 | 52.41 | 0.209 / 0.321 | 0 |
| C_habitacion | 46.24 | 45.10 | 44.23 | 0.314 / 0.641 | 0 |
| E_muro | 29.40 | 30.82 | 28.89 | 0.100 / 0.204 | 0 |
| E_habitacion | 25.86 | 26.43 | 25.89 | 0.151 / 0.356 | 0 |
| I_muro | 51.90 | 50.62 | 49.35 | 0.371 / 0.688 | 0 |
| I_habitacion | 52.51 | 47.94 | 45.89 | 1.043 / 1.721 | 0 |
| K_muro | 57.69 | 56.92 | 55.57 | 0.651 / 1.002 | 0 |
| K_habitacion | 47.16 | 47.01 | 45.99 | 0.635 / 0.988 | 0 |
| T_muro | 30.89 | 33.83 | 33.75 | 1.188 / 2.654 | 0 |
| T_habitacion | 28.85 | 27.89 | 30.51 | 2.348 / 6.162 | 0 |

El objetivo de 16,67 ms por fotograma / 60 FPS **NO está validado ni conseguido** en esta escena de comparación; la escena base también supera ese presupuesto. Los CSV adjuntos conservan CPU de fotograma, GPU, draw calls, memoria asignada de Unity y heap Mono. La CPU propia mide sólo Render del presentador; el GC propio cero se limita a ese recorrido caliente después de preparar recursos. El contador de GC global no está disponible (`NA`), y no se ha medido directamente el overdraw. No se certifica ausencia de asignaciones en todo el juego ni memoria total del proceso.

La revisión 4 se conserva en `Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery_R4_PerformanceBeforeOptimization`. La revisión 5 comparte las muestras del frente orgánico y evita conversiones/normales repetidas, conservando 24/36 segmentos según perfil. Los controles separados de pantalla completa A/T se guardan en `CinematicPerformance`; no son vídeos ni sustituyen los doce casos.

## Revisión visual y límites

Se revisan los fotogramas nativos de C, E y K como hojas de contacto y ampliaciones de inicio, transformación y entrega final. Las hojas son recortes escalados de las capturas originales, etiquetados fuera del render; no son una recreación del efecto. El detalle de 4K y los fotogramas originales quedan disponibles para inspección de esquinas, bisagras y frentes. No se detecta el z-fighting de la primera K ni el cambio de tono sRGB/lineal de la primera entrega. Esta revisión del agente no es aceptación artística del creador.

Diferencias y límites expresos: el encaje C es sutil y configurable; E adapta la amplitud al espacio real, por lo que no reproduce un despliegue completo cuando hay obstáculos; el material final y la iluminación pertenecen al juego y no a las láminas. Se heredan color, BaseMap, repetición, metalicidad y suavidad; otros mapas autorados, como normales complejas, se conservan en el Renderer definitivo y no se reproducen íntegramente en el material temporal. Los apoyos canónicos de selección y el contexto de restaurante permanecen visibles en las grabaciones.

Estas secuencias se aplican a muros nuevos y habitaciones rectangulares. Huecos, puertas, ventanas, módulos y movimientos conservan sus flujos existentes; no se certifican estas seis transformaciones sobre paredes complejas con huecos. No hay colliders nuevos, NPCs constructores, duplicación de datos ni transacciones VFX. No se afirma cobertura global de todos los sistemas del juego.

Las capturas por fotogramas reproducen la curva de animación determinista a 30 FPS y a media velocidad; no representan el rendimiento en directo. Las inspecciones de 4K usan el factor 2 de ScreenCapture del motor, no garantizan 60 FPS a 4K. Se solicitaron 2560 × 1440 en dos intentos y el render efectivo permaneció en 1920 × 1080 en este equipo: la validación nativa de 1440p queda PENDIENTE. Las 35 comprobaciones del recorrido de referencia pasan a su resolución efectiva, no certifican 1440p.

## Fuentes y reproducción

[Diseño vigente](../30_UI_UX/EDITOR_V2_CONSTRUCTION_EFFECTS.md) · [Referencias originales](../30_UI_UX/references/construction-effects-cinematics-20261019/README.md) · [Herramientas](../../Tools/BistroBuilder/ConstructionCinematics/README.md).

La escena, las tarifas y SurfaceLibrary conservan los hashes iniciales de este trabajo, que no equivalen necesariamente a los de HEAD porque el worktree ya estaba modificado. Los manifiestos adjuntos identifican fuentes, ensamblado probado, referencias y medios. La documentación global se regenera preservando el trabajo y el índice ajenos; el commit contiene sólo el alcance de esta revisión.

## Procedencia del último ajuste

La revisión 6 cambia únicamente el preview de E: guía neutra y superficie plegada provisional. A, C, I, K y T conservan las demostraciones y medidas de revisión 5; sus fuentes y shaders se comparan por hash contra la build actual, normalizando únicamente el identificador de revisión. E se graba y mide de nuevo en revisión 6 y se repiten las 124 comprobaciones funcionales de los seis efectos. Cada caso registra revisión y SHA del ensamblado que produjo sus fotogramas; no se presentan las grabaciones anteriores como capturadas por la última build.
