# Editor V2 — altura fija y reducción asistida — 16/10/2026

Build nativa: `Builds/Windows/EditorV2_WidthDepth_20261016`. Abrir con `ABRIR_EDITOR_V2_ACTUAL.cmd` en la raíz compartida.

- **630 comprobaciones Windows PASS**, con ratón Input System por el código de producción, capturas GPU y ausencia de Error/Exception/Assert inesperados.
- **504 comprobaciones Play Mode PASS** sobre las tres mesas y sus sillas reales.
- **607 comprobaciones de regresión de interfaz PASS**, incluidos campos/presets, catálogo, colocación provisional, rotación y persistencia.
- Compilación y build correctas. El informe conserva las advertencias previas del proyecto.

La altura no tiene campo, presets ni aro vertical. Las APIs de catálogo, provisional e instancia rechazan cambios de altura y los ejes X/Z conservan Y. El redimensionado sigue limitado a mesas con perfil paramétrico.

Las tres mesas se prueban ampliadas y equipadas con sillas reales mediante creación y colocación canónicas. Se intenta reducirlas al aforo original: cada lado aporta sus sillas sobrantes, sin duplicados. El gesto permite ver el resultado bloqueado y los resaltados; al soltar restaura medidas, aforo y poses, muestra el aviso con N plazas/M sillas y deja el dinero, ledger e historial intactos. Seleccionar una silla mantiene los resaltados; cerrar el aviso mantiene las marcas y una previsualización de traslado cancelada conserva la silla pendiente. No se vende ni almacena nada automáticamente.

La aceptación comprueba además geometría compensada, pies rígidos, límite de plazas, coste, cancelación, foco, Undo/Redo y JSON real de disco. La regresión comprueba una reducción libre de sillas que sí se aplica. La preparación que vacía el comedor y compra sillas adicionales existe solo en QA; la aplicación interactiva abre el restaurante original.

## Evidencia

[Windows](evidence/WIDTH_DEPTH_20261016/native.txt), [Play Mode](evidence/WIDTH_DEPTH_20261016/playmode.txt), [regresión UI](evidence/WIDTH_DEPTH_20261016/gallery-regression.txt), [build](evidence/WIDTH_DEPTH_20261016/BUILD_REPORT.txt), [huellas del binario y fuentes](evidence/WIDTH_DEPTH_20261016/verified-build.json).

[Reducción en directo](evidence/WIDTH_DEPTH_20261016/table_1_shrink_preview.png), [aviso y sillas señaladas](evidence/WIDTH_DEPTH_20261016/table_1_shrink_notice.png), [mesa ampliada con presupuesto](evidence/WIDTH_DEPTH_20261016/table_1_enlarging.png). Son capturas reales del ejecutable; la valoración visual humana del creador sigue pendiente.

Diseño vigente: [mesas paramétricas](../30_UI_UX/EDITOR_V2_TABLE_RESIZE.md), decisión D-042. No hay commit, merge ni publicación remota.