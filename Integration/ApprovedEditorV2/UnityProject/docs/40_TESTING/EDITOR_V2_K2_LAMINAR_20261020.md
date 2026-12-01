# Editor V2 — K2 Encaje laminar — 20/10/2026

## Resultado y alcance

K2 está implementado y validado técnicamente en la revisión 9, en `codex/construction-cinematics-v1-20261019`. El creador ha elegido el concepto K2; **la reproducción nativa está PENDIENTE DE SU REVISIÓN VISUAL**. No se declara reproducción idéntica ni aprobación por superar verificadores. A/C/E/I/T se conservan. La rama principal no se integra ni modifica: `3b279d717dac843dfb3294c2efa37afebc7d95d9`.

Se añaden láminas volumétricas con curvatura, pequeño bisel, sombra y juntas temporales. Un frente recorre las longitudes reales de las poses; ambos lados de una esquina comparten fase e inglete. La flexión máxima depende también de la anchura de la franja para no desproporcionar muros cortos. El volumen trasero es liso y el final lo dibujan los Renderer canónicos. El sello es breve. El Foley sintético tenue se crea una vez, respeta el volumen general y se detiene al cancelar.

El selector identifica K2, repite muro/habitación y permite 0,35×. Las demostraciones no compran ni alteran el documento. Los trazados normales siguen creando el comando canónico de inmediato.

## Build y reproducción

- Unity 6000.3.19f1, Windows64, BUILD=Succeeded, ERRORS=0, WARNINGS=12 previos.
- Build: `Builds/Windows/EditorV2_K2_Laminar_20261020`.
- Lanzador actualizado: `ABRIR_EDITOR_V2_ACTUAL.cmd`.
- Método: `BistroBuilderConstructionEffectsBuild.RunK2`.
- Entrada directa: `-bb-effects-k2-preview`, con Construir/K2 y demostración inicial.
- Galería local: `Builds/Windows/EditorV2_K2_Laminar_20261020/ReviewDelivery/index.html`.
- Ensamblado probado: `80BF3909BC38B6F040CECDFF6B28FCAD1CB6CEF0A609A71AE5D53311ECCE9EF1`.

Esta build se compila en el worktree Editor V2 que ya contiene numerosos cambios anteriores sin confirmar; el último commit por sí solo no reproduce la build. El manifiesto guarda los hashes de las fuentes concretas de esta revisión. No se ha probado un checkout limpio e independiente ni se ha hecho merge.

## Verificación ejecutada en el mismo ensamblado final

**254 comprobaciones nativas PASS** en `CinematicReview\20261020-072848_K`. Incluyen las dos construcciones reales K2, 48 combinaciones de calidad/estilo/tamaño/orientación, herencia de material, visibilidad original, entrega canónica y limpieza. Para K2 se comprueban vértices finitos, límites, normales unitarias, índices válidos y ausencia de asignaciones del método Render precalentado. Se muestrean 11.616 valores matemáticos del frente y cinco ingletes rotados. Se prueban interrupciones repetidas y que no aparecen colliders propios.

**124 comprobaciones funcionales PASS**: punteros reales sobre el selector, gestos de muro/habitación de los seis efectos, comando inmediato, historial, deshacer/rehacer interrumpido, Finance sin transacciones extra, cancelar, modo Superficies, desactivar y restauración de Renderer. Sin Error/Exception/Assert inesperados en los verificadores.

Estos contadores incluyen casos técnicos repetidos y no sustituyen revisión perceptiva. La regresión Workshop370 de la entrega anterior no se vuelve a presentar como prueba de esta build. No se añaden datos persistentes ni una autoridad de Save/Load.

La escena, tarifas y biblioteca de superficies coinciden por SHA256 con la instantánea previa de este trabajo, conservada en PROTECTED_BASELINE.json. Se conserva la advertencia previa de un script ausente en GameSystems; no se afirma ausencia global de advertencias o cierre de todo Editor V2.

## Evidencia visual

- Muros: 69 fotogramas nativos; habitación: 72.
- Cuatro MP4 normales/lentos, 1920 × 1080, codificados y verificados en resolución/duración.
- Las inspecciones 3840 × 2160 son capturas nativas Unity con factor 2, no juego en tiempo real a 4K.
- Se han inspeccionado las hojas de todos los fotogramas y los planos intermedios completos. No se detectan agujeros visibles en las esquinas ni restos al finalizar en estos recorridos.
- La imagen conceptual se identifica como generada; no se usa como captura del motor. El render nativo conserva el material y entorno actuales, distintos de la iluminación y textura de la ilustración conceptual.
- Los MP4 son montajes de fotogramas deterministas: silenciosos, 30 FPS normales y media velocidad. No prueban FPS reales ni el sonido. El sonido se evalúa en el ejecutable.

## Rendimiento medido

Intel Core i7-1355U / Iris Xe, D3D11, resolución efectiva 1920 × 1080. 120 muestras por perfil y caso; 720 en total, fuera de captura/codificación. Tabla en milisegundos, mediana:

| Caso | Escena base | Optimizada | Ultra | CPU propia Opt. | CPU propia Ultra |
|---|---:|---:|---:|---:|---:|
| Muro | 31.679 | 31.516 | 31.139 | 0.739 | 1.006 |
| Habitación | 27.806 | 28.254 | 28.770 | 0.801 | 1.096 |

El coste mediano de CPU propio se sitúa aproximadamente entre 0,74 y 1,10 ms. El máximo de bytes asignados dentro del método Render fue 0 tras preparación. No equivale a GC global cero ni incluye generación inicial de clips/recursos. El P95 de CPU propia Ultra llega a ~4,05 ms en habitación.

**La escena completa sigue sin alcanzar 60 FPS en este equipo**, incluida la base sin efecto. No inferir mejora causal a partir de medianas consecutivas de un portátil generalista: las condiciones térmicas y carga externa varían. Los CSV completos y perfiles constan en evidencia. No hay nueva validación nativa 1440p ni medición directa de overdraw.

## Límites

Cobertura de muros nuevos y habitaciones rectangulares, sin rediseñar la animación de topologías con huecos complejos. El material final es exactamente el canónico; no se garantiza paridad de todos los mapas avanzados durante la malla provisional. Audio funcional por código y volumen general, sin declarar evaluación artística del sonido. No hay nuevos cambios en muebles, catálogo, BBSIS, Navigation o Finance. La aceptación visual de K2 corresponde al creador después de probarlo.
