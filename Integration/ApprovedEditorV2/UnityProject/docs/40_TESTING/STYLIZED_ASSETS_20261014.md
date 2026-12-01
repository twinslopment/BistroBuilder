# Acabados estilizados y eliminación de prototipos — validación 14/10/2026

Estado: lote instalado en el proyecto conjunto Editor V2 R9 + SAVIC. No es un cierre general de BBFFVAS ni un merge a MASTER. Los cambios de este lote son locales; la instantánea GitHub anterior de la integración no los contiene.

- 14 prefabs: publicación validada mediante BBFFVAS, mismos IDs, mesh, colliders y pose. El lote inicial validaba 17; tres prototipos se eliminaron definitivamente por instrucción posterior del creador.
- Catálogo: 28 artículos. Mesa básica, Mesa básica de 4 plazas y Planta decorativa de prueba no conservan definición de compra ni resolución legacy de guardado. Eliminados prefabs, definiciones, perfiles particulares, miniaturas y los dos manifiestos SAVIC correspondientes; limpiados catálogos y perfiles de distribución.
- 483 comprobaciones Play Mode PASS: catálogo nativo, variantes de UI, selección, dimensiones, rotación, Undo/Redo, transacciones y round-trip real JSON de una partida nueva. Incluye ausencia de los tres eliminados en catálogo, persistencia y escena.
- Eliminadas 12 instancias: diez de Prototype_Restaurant y dos de la escena de recuperación. Después se recompone la muestra con diez mesas reales de los tres modelos SAVIC ya vestidos, IDs nuevos y las capacidades correspondientes. Las 28 sillas conservan IDs, prefabs y materiales; cambian su pose y asociación para coincidir con los slots canónicos. El resto de componentes sobrevivientes es idéntico salvo referencias eliminadas y enlaces de jerarquía. No se traslada la escala ni el pivot elevado de los antiguos cubos.
- SAVIC utiliza dos recetas internas sin renderer, mesh ni definición de catálogo. Publicación fresca de modelos GLB reales de dos y cuatro plazas PASS; los fixtures del ensayo fueron eliminados y el catálogo restaurado. Los modelos fuente sólo se copiaron temporalmente, cambiando metadatos de generador para ejercer una identidad distinta; geometría y binarios de origen conservados.
- Prueba de nueva entrega: el acabado global sigue piezas nuevas y sus cuatro slots; no modifica el helper de gameplay externo a Visual. Los overrides de zonas mantienen sus validaciones de linaje.
- Diagnóstico de mesas: apagado por defecto, materiales temporales propios, cleanup, conservación del bloque de propiedades y prioridad de una apariencia asignada posteriormente.
- Miniaturas: derivados reales 1024 px de los modelos ya revestidos, publicados al catálogo y a BBFFVAS. El cambio de cámara genérica corrige la toma desde debajo; las cámaras de Seating/R9 se conservan.
- Windows Unity 6000.3.19f1: Succeeded, cero errores y 13 advertencias existentes. GPU Intel Iris Xe, 1920 × 1080, FullScreenWindow, `CAPTURE_COMPLETE` posterior a la build final.
- SHA baseline comprobado antes de cada archivo afectado; instalación con respaldo y recibo. Comparación SHA posterior de cada archivo instalado. Las seis fotos R9 y todos los GLB fuente son idénticos al baseline.

[Galería antes/después](../30_UI_UX/STYLIZED_ASSETS_20261014.md)

![Vista nativa final](../30_UI_UX/media/STYLIZED_ASSETS_20261014/PlayerQA/ReviewStartup_Fullscreen.png)

## Evidencias

Los informes reproducibles están en [evidence/STYLIZED_ASSETS_20261014](evidence/STYLIZED_ASSETS_20261014/): `finish-validation.txt`, `removal.txt`, `table-publication.txt`, `delta-validation.json`, `compatibility.txt`, `gallery-functional.txt`, `build-report.txt`, `gpu-startup.txt`, `installed.json`.

La compilación actual se entrega en `Builds/Windows/EditorV2_StyledAssets_Categories_20261014`, con nombre de aplicación BistroBuilder Editor V2 SAVIC y almacenamiento independiente de las builds R9 anteriores. Los tres prototipos se eliminan del proyecto activo, sin modo legacy ni entradas ocultas. Se han borrado los 11 slots antiguos de desarrollo de este proyecto; la función de guardar partidas nuevas sigue disponible.
