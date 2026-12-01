# Catálogo SAVIC — grupos y textos de producto — 14/10/2026

Estado: corrección instalada en el proyecto conjunto. 483 comprobaciones Play Mode PASS; build Windows cero errores y 13 advertencias; captura de paneles real CAPTURE_COMPLETE.

El dominio Furniture conserva valor 0. SAVIC completa la subcategoría ausente desde el tipo canónico: StorageFurniture → storage y BarCounter → bar. La publicación inicial y la reutilización siguen la misma regla; una subcategoría ya autorada se conserva.

Mesas usa el grupo visual 2004 y excluye storage/shelving/bar/counter; Almacenamiento usa el grupo 2002 existente. B9 conserva su consulta genérica Furniture0. Los relacionados se agrupan con la misma metadata y respetan el filtro activo. Los accesos por sección conservan el grupo visual apropiado.

Auditoría de diez Generic publicados: corregidos el armario y el mostrador. El resto conserva categoría/subcategoría. Ensayo de repetición idempotente y preservación de metadata manual PASS. Identidad, prefab, geometría, materiales, fotos, precio y reglas espaciales se mantienen.

Los defaults reconocidos de descripciones Generic/Table describen el producto sin términos de implementación. Los textos manuales se conservan. La reparación no regenera miniaturas.

Pruebas con clics reales Mesas/Almacenamiento, búsqueda, destacado y relacionados; regresiones de filtros, favoritos, recientes, colocación, edición, Undo/Redo y Save/Load PASS.

![Almacenamiento](../30_UI_UX/media/STYLIZED_ASSETS_20261014/PlayerQA/Panels_Storage.png)

Compilación actual: `Builds/Windows/EditorV2_StyledAssets_Categories_20261014/BistroBuilder_EditorV2_SAVIC.exe`. [Galería de los 14 acabados](../30_UI_UX/STYLIZED_ASSETS_20261014.md).

Los batches registran una incidencia del índice Search de UnityEditor al arrancar; su stack está en UnityEditor.Search, fuera del runtime del juego. El flujo funcional y la build pasan; la captura standalone valida la presentación real. No se presenta esta incidencia del editor como un error corregido del juego.
