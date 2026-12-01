# Editor V2 — A · Miniaturas 3D — 19/10/2026

## Decisión y entrega

El creador elige expresamente A y exige reproducir el diseño aprobado. Se incorpora la imagen original al proyecto, sin redibujar las seis herramientas ni retocar sus píxeles RGB. Fuente: `Assets/Resources/BistroBuilder/Construction/WorkshopA/Approved.png`, SHA256 `A3D5F82E0A9F4626AE8E5AC5944B075AA0574C63DC52FA845703DC7E77A56888`.

Las seis casillas muestran el mismo arte y conservan su proporción. Cada una sigue siendo un Button nativo que activa su herramienta canónica; el dorado se aplica al fondo según el estado real. No se muestran los iconos geométricos anteriores ni títulos superpuestos. Atlas/material compartidos y cuatro vértices por control; no se renderizan escenas 3D adicionales durante el uso. El pie de presupuesto permanece fijo y el contenido del taller continúa dentro de su scroll.

## Verificación visual

La prueba captura la barra real del ejecutable y la compara con la imagen original mostrada mediante RawImage a idéntico tamaño y posición. La referencia de comparación utiliza directamente Approved.png, no la máscara ni una reconstrucción de las miniaturas. Se activa explícitamente Pared antes de medir, porque la sincronización canónica de la familia de herramientas inicia la sección en Seleccionar.

Resultado a 1920 × 1080: 63.000 píxeles comparados, error absoluto medio por canal de 0,009386 sobre 255, cero píxeles con diferencia superior a 3/255. Las diferencias residuales corresponden a muestreo/subpíxel entre la imagen única y sus seis controles; el arte fuente es idéntico byte a byte al aprobado. Se conservan las dos capturas de la barra y el resultado numérico. Los seis estados de selección también se inspeccionan visualmente en capturas reales.

La primera medición se conservó como evidencia de desarrollo: no activaba Pared después de la sincronización canónica, comparaba una casilla desactivada contra la referencia dorada y fue rechazada por el verificador. La medición posterior exige y comprueba explícitamente ese estado antes de comparar. No se ha relajado la tolerancia para obtener PASS.

## Verificación funcional y build

Recorrido Windows: 370 comprobaciones PASS. Incluye imagen original y shader soportado, proporción por casilla, ausencia de gráficos anteriores, raycast real, selección exclusiva de cada herramienta, parámetros, ratón en escena, veinte acabados, destinos, presupuesto, cargo exacto a Finance, Aplicar/Descartar, Undo/Redo y Save/Load. También se comprueban los límites del panel y la separación del scroll/pie a 1920 × 1080 y 1280 × 720. Sin Error, Exception o Assert inesperados durante el recorrido. Persiste la advertencia anterior de script ausente en GameSystems.

Build de Windows: `Builds/Windows/EditorV2_WorkshopA_20261019/BistroBuilder_EditorV2.exe`. El lanzador estable `ABRIR_EDITOR_V2_ACTUAL.cmd` apunta a esta revisión. Inicio de revisión a resolución nativa, pantalla completa sin bordes, con Pared activa. La escena canónica, las tarifas y SurfaceLibrary conservan sus hashes; no se modifican reglas, precios, documentos de partida ni autoridades.

Los informes y capturas finales se conservan en `docs/40_TESTING/evidence/workshop-a-20261019/`; las seis capturas de selección y el resto de roles están en `WorkshopDQA` junto al ejecutable. El manifiesto registra fuentes, arte y build. Esta entrega no constituye el cierre global de Editor V2 ni la integración en MASTER.

## Rendimiento

Misma carga visible de 1.000 fotogramas en la build final, 1920 × 1080, i7-1355U / Iris Xe, límite de 60 FPS, 15 MeshFilters con LOD nativo y umbral 1. Resultado PASS y cero errores registrados. Esta carga mide Superficies, cámara y selección de mobiliario; la barra A se comprueba por separado en el recorrido funcional y visual. No se presenta esta muestra como garantía de 60 FPS constantes.

| Carga | Mediana ms | P95 ms | Máximo ms |
|---|---:|---:|---:|
| surfaces_idle | 16,76 | 24,89 | 39,49 |
| surfaces_camera_zoom | 21,33 | 38,89 | 51,27 |
| surface_changes_cold | 16,78 | 28,71 | 74,58 |
| furniture_selection | 16,78 | 29,07 | 70,32 |
| product_photo_zoom | 16,71 | 24,67 | 31,80 |

