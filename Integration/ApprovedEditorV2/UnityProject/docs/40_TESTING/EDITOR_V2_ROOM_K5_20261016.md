# Editor V2 — local, barra real y selección K5 — 16/10/2026

Build nativa: `Builds/Windows/EditorV2_RoomK5_20261016`. Acceso estable: `ABRIR_EDITOR_V2_ACTUAL.cmd` en la raíz compartida. Diseño vigente: [K5 y local delimitado](../30_UI_UX/EDITOR_V2_K5_PREMISES.md), D-043/D-044; las restricciones de D-042 siguen activas.

## Resultado verificado

- **682 comprobaciones Windows PASS** sobre la build final, con entrada de ratón por el código de producción, capturas GPU en 1920 × 1080 y ausencia de Error/Exception/Assert inesperados.
- **48 comprobaciones Play Mode PASS** del conjunto local/barra/K5, repetidas dentro de la aceptación Windows. Las 682 ya incluyen estas comprobaciones; no se suman como pruebas distintas.
- **504 comprobaciones Play Mode PASS** del redimensionado de las tres mesas y sus sillas.
- **607 comprobaciones de regresión de interfaz PASS**.
- **SAVIC Bar Seat Binding Self-Test PASS**: asociación nativa uno a uno, aislamiento provisional, ocupación, protección de plazas ocupadas, alturas/facing/acceso inválidos, cuerpo ajeno y limpieza.
- Build Windows correcta, **0 errores y 13 advertencias**. Las advertencias se conservan en el informe; no se presenta la compilación como libre de advertencias.

## Cobertura

Se comprueba la desaparición del fixture gris, del bloque de cocina y de sus cilindros. La barra real tiene cuatro plazas e identidades únicas; los cuatro taburetes independientes pasan asociación y Placement/BBSIS, mientras que un taburete introducido en el sólido curvo sigue bloqueado. El catálogo contiene una única barra y la definición publicada anterior continúa disponible para cargar partidas antiguas.

Las cuatro paredes respetan el límite original de 20 × 20 m. Los cuatro huecos de ventana y el de entrada atraviesan realmente su malla; a su lado se mantiene la colisión del sólido. Las paredes base no se duplican dentro del documento del jugador y permanecen tras recargar los muebles.

La GPU dibuja la K5 sobre una silla real, sin crear `ChairOutlines`. La microoscilación cambia entre frames sin superar un píxel por eje. Las poses, escalas, dinero, ledger e historial de todos los muebles permanecen idénticos. Deseleccionar elimina el resaltado. El guardado JSON real de disco restaura los 43 muebles y las cuatro asociaciones de barra sin recomprarlos.

La aceptación Windows conserva el arrastre E de ancho/profundidad, precisión, coste, cancelación por foco/Escape, Undo/Redo, altura bloqueada, geometría proporcionada, aforo adaptativo y reducción con sillas sobrantes sobre las tres mesas. La preparación que vacía el comedor para estas pruebas solo existe bajo la bandera de QA; la aplicación interactiva abre el local con los muebles instalados.

## Evidencia

[Windows final](evidence/ROOM_K5_20261016/native.txt), [Play Mode local/K5](evidence/ROOM_K5_20261016/room-playmode.txt), [mesas](evidence/ROOM_K5_20261016/table-regression.txt), [interfaz](evidence/ROOM_K5_20261016/gallery-regression.txt), [contrato de taburetes](evidence/ROOM_K5_20261016/bar-seat-binding.txt), [informe de build](evidence/ROOM_K5_20261016/BUILD_REPORT.txt), [hashes de binario y fuentes](evidence/ROOM_K5_20261016/verified-build.json).

[Local con barra y ventanas](evidence/ROOM_K5_20261016/00_local_barra_paredes_ventanas.png), [selección K5](evidence/ROOM_K5_20261016/01_k5_seleccion_oscilante.png), [sillas sobrantes resaltadas](evidence/ROOM_K5_20261016/table_1_shrink_notice.png). Son capturas reales del ejecutable. [JSON del local](evidence/ROOM_K5_20261016/room-structure.json) y [JSON de mesas redimensionadas](evidence/ROOM_K5_20261016/table-structure.json).

La revisión visual observa paredes/ventanas, geometría real de barra/taburetes y selección sin recuadros. Una imagen fija no demuestra por sí sola la animación; la prueba temporal y el ejecutable permiten comprobarla. No se certifica una jornada completa de servicio, todas las rutas de clientes/camareros ni igualdad absoluta con un mockup. La aprobación visual del creador está pendiente. Sin commit, merge ni publicación remota.
