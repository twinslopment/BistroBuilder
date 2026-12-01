# Editor V2 — K2 breve — revisión 10 — 20/10/2026

K2 se implementa con el ritmo autorizado y se verifica en Windows. **K2 breve, revisión 10, aprobada por el creador el 20/10/2026.** Rama `codex/construction-cinematics-v1-20261019`; MASTER permanece en `3b279d717dac843dfb3294c2efa37afebc7d95d9`, sin integrar esta revisión.

## Resultado concreto

- Habitación de referencia: 750 ms. Tamaños pequeños/grandes se limitan a 650–900 ms según perímetro, sin distinguir función cocina/salón/baño.
- Muro de referencia: 400 ms, limitado a 340–460 ms.
- Respuesta inicial: 50 ms. Sellado final: 120 ms, incluidos en el total. Avance casi constante sin detenerse en esquinas.
- Extremos redondeados en tres pasos, franja de 75 cm con flexión nominal de 6,5 cm acotada en muros cortos, sombreado local de junta y filamento continuo.
- UV métricas separadas en tapas y caras. Render final y materiales canónicos restituidos.
- Dimensiones de previsualización y confirmación independientes. Se puede iniciar otro gesto durante el anterior; cancelar el segundo conserva el documento ya confirmado.
- Foley de cierre de 105 ms, sincronizado con el sellado, volumen general y velocidad de reproducción.

## Evidencia ejecutada

Build Windows64 Unity 6000.3.19f1: Succeeded, 0 errores, 12 advertencias previas. Ensamblado final `B407AF17A8A0592DAB3D3DE25C20335159E47D2511ED2755C7C70DBDC18EC2A7`.

**272 comprobaciones nativas PASS**: construcciones reales de muro/habitación, matriz de 48 variantes de calidad/estilo/tamaño/orientación, restauración de materiales/Renderer, límites de geometría, muestras temporales, dimensiones independientes y limpieza. **131 comprobaciones funcionales PASS**: selector real, gestos de los seis efectos, historial/Finance, entrada siguiente mientras K2 sigue activa, cancelación y control de cámara lenta mediante raycast de UI.

El primer intento funcional de esta revisión se detuvo con 126 comprobaciones antes de pulsar cámara lenta: el verificador reactivaba el presentador e intentaba pulsar su panel en el mismo fotograma. Se añadió una espera de dos fotogramas de layout; se conservaron informe/log rechazados y se repitieron compilación, funcional y captura sobre el ensamblado final. No se presenta el intento fallido como PASS.

No se repite ni atribuye a esta build la regresión histórica Workshop370. No se añaden datos persistentes, comandos de Finance, colliders ni autoridad espacial/nav. Escena, tarifas y biblioteca de superficies coinciden por SHA con la instantánea previa. La advertencia previa de script ausente en GameSystems sigue fuera de este alcance.

## Previsualización reproducible

Build `Builds/Windows/EditorV2_K2_Breve_20261020`; método `BistroBuilderConstructionEffectsBuild.RunK2Short`. Lanzador estable actualizado a esta build después de validar. `Run-K2Native.ps1 -Short -Mode Interactive` abre Construir/K2 con demos y cámara lenta.

Galería `ReviewDelivery/index.html`: cuatro vídeos normales/lentos, inspecciones Unity de 3840 × 2160 y comparación con la revisión 9. Los vídeos principales incluyen 100 ms de guía y 200 ms de pausa final. Las ocho comparativas de acción normal/lenta excluyen esas pausas en ambas versiones y copian los JPEG originales sin modificar píxeles. COMPARISON_PROVENANCE conserva hashes y geometría.

La comparación usa las mismas cámara y luz y el mismo emplazamiento de partida. Dimensiones canónicas registradas: K_muro anterior 4.50 m, actual 4.50 m; K_habitacion anterior 4.25 × 3.50 m, actual 4.25 × 3.50 m. No se reescala la geometría para comparar. La duración actual procede del comando real:

- K_muro: 0.3988 s; respuesta 0.050 s; sello 0.120 s.
- K_habitacion: 0.7575 s; respuesta 0.050 s; sello 0.120 s.

## Medición y límites

120 muestras por perfil Baseline/Optimized/Ultra y por caso: 720 en total, fuera de capturas/codificación. Equipo Iris Xe/i7-1355U, resolución efectiva 1920 × 1080. Milisegundos, mediana:

| Caso | Base | Optimizada | Ultra | CPU propia Opt. | CPU propia Ultra |
|---|---:|---:|---:|---:|---:|
| Muro | 34.596 | 37.206 | 36.515 | 1.243 | 2.003 |
| Habitación | 28.012 | 28.287 | 27.652 | 1.080 | 1.222 |

Los CSV guardan P95, draw calls, memoria y contador de bytes del método de presentación. Un valor cero de este contador no garantiza GC global nulo ni cubre inicialización. No se deduce una mejora causal de medianas consecutivas de un portátil generalista. Los vídeos deterministas a 30 FPS no prueban rendimiento real; 4K usa factor de captura 2 y no es una medición de juego a 4K. Sin nueva validación nativa 1440p.

La revisión permanece sobre un worktree Editor V2 con cambios anteriores sin confirmar. El manifiesto registra las fuentes concretas; no se valida un checkout limpio independiente. Cobertura de muros nuevos y habitaciones rectangulares, sin rehacer topologías complejas con huecos ni garantizar todos los mapas avanzados del material provisional. La iluminación y material actuales difieren de la ilustración conceptual; no se declara reproducción idéntica por los PASS técnicos.


## Aprobación del creador — 20/10/2026

El creador confirma «ok, pues asi lo dejamos» tras la entrega de esta revisión. Quedan aprobados el aspecto y el ritmo actuales de K2 breve, revisión 10, sobre el ensamblado identificado arriba. Se conserva el código y la animación sin cambios. La aprobación se limita a esta versión de K2; no cierra los demás efectos ni autoriza integración en MASTER. Registro: `evidence/k2-breve-20261020/USER_APPROVAL.json`. Los informes originales de captura y pruebas se conservan como evidencia histórica anterior a esta decisión.
