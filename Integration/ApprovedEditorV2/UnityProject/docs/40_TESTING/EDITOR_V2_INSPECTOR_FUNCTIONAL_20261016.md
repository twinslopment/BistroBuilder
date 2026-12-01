# Editor V2 — conexión funcional del inspector — 16/10/2026

## Resultado comprobado

- **1540 comprobaciones nativas PASS**, ejecutadas sobre la build Windows final a 1920 × 1080.
- **607 comprobaciones de regresión UI PASS**: catálogo/filtros, campos/presets, validación, favoritos, zoom, rotación, historial y persistencia.
- **28 artículos y 112 variantes** aplicados a instancias provisionales reales a través del flujo del catálogo. Cancelar no cambia dinero, historial ni muebles registrados.
- Clics de puntero sobre Variantes y el selector de Materiales en mesas, sillas y barra colocadas; comprobación de los materiales efectivos de sus renderers.
- Deshacer/Rehacer de variante y de superficie individual; Duplicar con acabado/escala conservados y devolución exacta al deshacer la compra.
- JSON real en disco con variante y combinación por superficie; reconstrucción canónica exacta, rechazo de IDs desconocidos y carga de datos antiguos sin configuración de acabado.
- Build **sin errores**. Consola nativa sin Error, Exception ni Assert inesperados.

La misma ejecución repite la aceptación anterior de ficha B, local/K5 y redimensionado de mesas, con geometría compensada, huecos de comensales, sillas sobrantes, altura bloqueada, cobro de ampliación, Undo/Redo y guardado/carga.

## Evidencia

[Prueba nativa completa](evidence/INSPECTOR_FUNCTIONAL_20261016/native.txt) · [regresión UI](evidence/INSPECTOR_FUNCTIONAL_20261016/gallery.txt) · [build](evidence/INSPECTOR_FUNCTIONAL_20261016/BUILD_REPORT.txt) · [contenido publicado](evidence/INSPECTOR_FUNCTIONAL_20261016/content.txt) · [hashes](evidence/INSPECTOR_FUNCTIONAL_20261016/verified-build.json).

[Mesa](evidence/INSPECTOR_FUNCTIONAL_20261016/finishes_mesa.png) · [silla](evidence/INSPECTOR_FUNCTIONAL_20261016/finishes_silla.png) · [barra](evidence/INSPECTOR_FUNCTIONAL_20261016/finishes_barra.png) · [JSON de acabados](evidence/INSPECTOR_FUNCTIONAL_20261016/finish-structure.json).

El PASS acredita estas rutas y sus regresiones concretas. La valoración estética de los tonos corresponde al creador; no certifica la terminación global de Editor V2 ni una jornada completa de servicio. Las variantes son tonales de los materiales reales y no añaden particiones geométricas inexistentes. No se cambia la tarifa de acabados ni se atribuyen nuevos precios a Finance.

[Diseño y fronteras](../30_UI_UX/EDITOR_V2_INSPECTOR_FINISHES.md). Build de revisión: `Builds/Windows/EditorV2_InspectorFunctional_20261016`, acceso estable `ABRIR_EDITOR_V2_ACTUAL.cmd`. Sin commit, merge ni publicación remota.
