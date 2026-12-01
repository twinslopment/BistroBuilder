# Editor V2 — redimensionado E — aceptación Windows

Entrega iniciada el 15/10/2026 y revisada el 16/10/2026. [Diseño aprobado y contratos](../30_UI_UX/EDITOR_V2_RESIZE_E.md).

## Resultado comprobado

- EXE Unity Windows x64, pantalla completa física 1920 × 1080: **105 comprobaciones nativas PASS**.
- Regresión integrada de catálogo, paneles, transformaciones e historial: **604 comprobaciones Play Mode PASS**.
- Build: BUILD=Succeeded · ERRORS=0 · WARNINGS=13 · UNITY=6000.3.19f1 · UTC=2026-10-16T06:54:52.9180265Z.
- Capturas GPU con comprobación de contenido visible; no se acepta una imagen negra como evidencia visual.
- Aprobación visual del ejecutable por el creador pendiente. No se declara cerrado globalmente Editor V2 ni identidad por píxel con la maqueta.

## Recorrido real

Selección de una mesa publicada y creación canónica en un espacio validado. Las tres dimensiones mantienen el apoyo/cara opuesta y actualizan sus campos del inspector. La preview continua no cobra ni registra entradas por fotograma. Rechazo de medidas inválidas y de gasto no autorizable; rollback espacial sin cobro. Press/drag/release reales mediante eventos nativos Input System: el aro captura el ratón, el asset cambia, el presupuesto coincide con el cargo al soltar y el historial incorpora una sola acción. Undo/Redo repetidos restauran escala, posición y céntimos exactos. Escape y pérdida de foco cancelan. Round-trip JSON a través del proveedor canónico de estructura conserva identidad, posición y escala sin duplicar dinero ni assets.

Los eventos de ratón son sintéticos dentro del mismo Input System del ejecutable; no se presentan como una prueba manual realizada por una persona. El editor batch validó previamente las APIs de los tres ejes, anclaje y cancelación; su entrada de ratón sin Game View no se utiliza como aceptación del input Windows. La ejecución oculta inicial produjo capturas negras y se repitió con ventana visible antes de aceptar la evidencia gráfica.

## Evidencia

- [Informe nativo](evidence/RESIZE_E_20261016/functional.txt)
- [Regresión del conjunto](evidence/RESIZE_E_20261016/gallery-regression.txt)
- [Build](evidence/RESIZE_E_20261016/BUILD_REPORT.txt)
- [Selección](evidence/RESIZE_E_20261016/01_seleccion.png)
- [Arrastre y coste](evidence/RESIZE_E_20261016/02_arrastre_ancho.png)
- [Aplicado](evidence/RESIZE_E_20261016/03_aplicado.png)
- [Altura](evidence/RESIZE_E_20261016/04_arrastre_altura.png)
- [Estructura capturada](evidence/RESIZE_E_20261016/structure.json) y [ledger capturado](evidence/RESIZE_E_20261016/finance.json).

Build independiente: `Builds/Windows/EditorV2_ResizeE_20261015/BistroBuilder_EditorV2_ResizeE.exe`. Lanzador: `ABRIR_PANTALLA_COMPLETA.cmd`. La build fotográfica anterior se conserva. No hay commit, push ni integración a MASTER en esta entrega.