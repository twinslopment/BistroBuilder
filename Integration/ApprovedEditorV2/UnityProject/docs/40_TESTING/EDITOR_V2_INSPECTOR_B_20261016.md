# Editor V2 — inspector B · Ficha editorial — 16/10/2026

Referencia definitiva: imagen B adjunta por el creador, conservada en [la fuente de diseño](../30_UI_UX/EDITOR_V2_INSPECTOR_B.md). La petición anterior de D queda sustituida por esa aclaración. Build Windows: `Builds/Windows/EditorV2_InspectorB_20261016`; acceso estable `ABRIR_EDITOR_V2_ACTUAL.cmd`.

## Resultado

- **987 comprobaciones Windows PASS** sobre el ejecutable final, incluidas las pruebas nuevas del inspector y la aceptación de local/K5 y redimensionado.
- **607 comprobaciones de regresión Play Mode PASS**: catálogo, campos/presets, validación, favoritos, zoom, rotación, historial y guardado/carga reales.
- Recorrido de **28 artículos publicados** con comprobación de identidad, foto centrada sin deformación, nombre, medidas, política de edición y totalidad de materiales/variantes.
- Capturas reales GPU a **1920 × 1080**, tanto en catálogo como seleccionando mesa, silla y barra colocadas.
- Build correcta: **0 errores, 13 advertencias** conservadas en su informe. Consola de aceptación sin Error/Exception/Assert inesperados.

La UI nativa comparte el mismo panel para los artículos del catálogo y los muebles colocados. El arco usa stencil real, el marco utiliza geometría de interfaz, y textos/campos/favoritos/zoom son controles operativos. El coste tiene una franja fija con importe destacado; se verifica una ampliación no nula desde el catálogo y la compra del provisional por base más ampliación, con devolución/reaplicación exactas mediante Undo/Redo. Se mantienen los datos e imágenes de cada asset. El panel no utiliza la imagen del mockup como una pantalla estática ni incorpora un navegador.

## Cobertura funcional

La prueba recorre los artículos del catálogo real, comprueba que cada ficha conserva su nombre/foto, sus medidas actuales y su política de tamaño. La proporción del sprite se conserva al cubrir el arco y el título se ajusta sin desbordar. Las tiras incluyen las variantes publicadas y al menos una muestra de material, con máscara y scroll horizontal acotado. El zoom/favorito reciben un raycast real de EventSystem; se restaura el estado de favoritos tras probarlo. Consultar las fichas no modifica poses, escala, dinero, ledger ni historial.

La selección de mundo utiliza el mismo diseño y oculta la ficha de catálogo. Una mesa muestra capacidad/sillas y coste real en reposo; una silla o barra conserva medidas de consulta y no muestra una cotización ficticia. Los aros E siguen actualizando los campos y el presupuesto. La aceptación previa que forma parte del mismo ejecutable verifica asimismo barra/taburetes, aperturas del local, K5, arrastre mediante Input System, geometría compensada, aforo, bloqueo de altura, reducción con sillas sobrantes, cancelación, Undo/Redo y JSON de disco.

La primera ejecución nativa detectó la conversión indebida de las tiras por el normalizador 21C. La corrección protege explícitamente el layout de estas tiras y conserva el contrato de las demás regiones. Se mantiene el [informe del fallo inicial](evidence/INSPECTOR_B_20261016/native-r1-failed.txt) como trazabilidad; el PASS corresponde a la build final corregida.

## Evidencia

[Windows final](evidence/INSPECTOR_B_20261016/native.txt), [regresión UI](evidence/INSPECTOR_B_20261016/gallery-regression.txt), [build](evidence/INSPECTOR_B_20261016/BUILD_REPORT.txt), [hashes de binario y fuentes](evidence/INSPECTOR_B_20261016/verified-build.json).

[Mesa seleccionada](evidence/INSPECTOR_B_20261016/inspector_b_world_mesa.png), [silla seleccionada](evidence/INSPECTOR_B_20261016/inspector_b_world_silla.png), [barra seleccionada](evidence/INSPECTOR_B_20261016/inspector_b_world_barra.png). Las fotografías `inspector_b_catalog_*.png` de la misma carpeta documentan las distintas familias. [Reducción y aviso](evidence/INSPECTOR_B_20261016/table_1_shrink_notice.png) · [JSON final](evidence/INSPECTOR_B_20261016/table-structure.json).

[Coste previsto en el catálogo](evidence/INSPECTOR_B_20261016/inspector_b_coste_catalogo.png) · [Coste sincronizado con el arrastre real](evidence/INSPECTOR_B_20261016/02_arrastre_ancho.png).

La igualdad visual final la valora el creador. Las imágenes y opciones dependen de la autoría real del mueble: no se inventan cinco acabados donde solo existe el original, ni se habilita el redimensionado fuera de mesas. La edición de acabados conserva las acciones ya disponibles, incluyendo consulta en selección de mundo. No se certifica una jornada completa de servicio ni el cierre global de Editor V2. Sin commit, merge ni publicación remota.
